#if MAC
using System;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace OnionMedia.Avalonia.Mac.Services;

/// <summary>
/// Minimal binding to the UserNotifications framework (UNUserNotificationCenter) through the Objective-C runtime.
/// Only the calls the app needs are bound; everything is blittable, so it works with NativeAOT.
/// Requires the app to run from a signed .app bundle; otherwise <see cref="IsAvailable"/> is false.
/// </summary>
internal static class MacNotificationCenter
{
    public const string FileCategory = "file";
    public const string FolderCategory = "folder";
    public const string PlayAction = "play";
    public const string RevealAction = "reveal";
    public const string OpenFolderAction = "openfolder";

    /// <summary>Raised with the action identifier and the path the notification was created with.</summary>
    public static event Action<string, string?>? ActionInvoked;

    public static bool IsAvailable { get; private set; }

    private static IntPtr center;
    private static IntPtr delegateInstance;
    private static IntPtr authorizationBlock;
    private static IntPtr addRequestBlock;

    // Reverse P/Invoke targets must stay referenced, otherwise the GC could collect them while native code still holds the pointer.
    private static readonly DelegateHandler ResponseHandler = OnResponseReceived;
    private static readonly DelegateHandler WillPresentHandler = OnWillPresent;
    private static readonly AuthorizationHandler AuthorizationDoneHandler = OnAuthorizationDone;
    private static readonly ErrorHandler AddRequestDoneHandler = OnAddRequestDone;

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate void DelegateHandler(IntPtr self, IntPtr cmd, IntPtr center, IntPtr arg, IntPtr completionHandler);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate void AuthorizationHandler(IntPtr block, byte granted, IntPtr error);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate void ErrorHandler(IntPtr block, IntPtr error);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate void CompletionWithOptions(IntPtr block, nuint options);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate void Completion(IntPtr block);

    public static void Initialize(string playTitle, string openFolderTitle)
    {
        try
        {
            if (!OperatingSystem.IsMacOS() || IsAvailable) return;

            // Without a bundle identifier (e.g. "dotnet run") UNUserNotificationCenter raises an uncatchable Objective-C exception.
            if (Msg(Msg(Class("NSBundle"), Sel("mainBundle")), Sel("bundleIdentifier")) == IntPtr.Zero) return;
            NativeLibrary.Load("/System/Library/Frameworks/UserNotifications.framework/UserNotifications");

            center = Msg(Class("UNUserNotificationCenter"), Sel("currentNotificationCenter"));
            if (center == IntPtr.Zero) return;

            authorizationBlock = CreateGlobalBlock(Marshal.GetFunctionPointerForDelegate(AuthorizationDoneHandler));
            addRequestBlock = CreateGlobalBlock(Marshal.GetFunctionPointerForDelegate(AddRequestDoneHandler));
            delegateInstance = CreateDelegate();
            Msg(center, Sel("setDelegate:"), delegateInstance);
            Msg(center, Sel("setNotificationCategories:"), CreateCategories(playTitle, openFolderTitle));
            Msg(center, Sel("requestAuthorizationWithOptions:completionHandler:"), AuthorizationAlert | AuthorizationSound, authorizationBlock);
            IsAvailable = true;
        }
        catch (Exception e)
        {
            Console.WriteLine("Native notifications are not available: " + e.Message);
        }
    }

    public static void Show(string title, string body, string? category = null, string? path = null)
    {
        var content = Msg(Msg(Class("UNMutableNotificationContent"), Sel("alloc")), Sel("init"));
        Msg(content, Sel("setTitle:"), Str(title));
        Msg(content, Sel("setBody:"), Str(body));
        if (category is not null) Msg(content, Sel("setCategoryIdentifier:"), Str(category));
        if (path is not null) Msg(content, Sel("setUserInfo:"), Msg(Class("NSDictionary"), Sel("dictionaryWithObject:forKey:"), Str(path), Str("path")));

        var request = Msg(Class("UNNotificationRequest"), Sel("requestWithIdentifier:content:trigger:"), Str(Guid.NewGuid().ToString()), content, IntPtr.Zero);
        Msg(center, Sel("addNotificationRequest:withCompletionHandler:"), request, addRequestBlock);
    }

    private const nuint AuthorizationSound = 1 << 1;
    private const nuint AuthorizationAlert = 1 << 2;
    private const nuint PresentList = 1 << 3;
    private const nuint PresentBanner = 1 << 4;

    private static IntPtr CreateCategories(string playTitle, string openFolderTitle)
    {
        var play = CreateAction(PlayAction, playTitle);
        var reveal = CreateAction(RevealAction, openFolderTitle);
        var openFolder = CreateAction(OpenFolderAction, openFolderTitle);

        var fileCategory = CreateCategory(FileCategory, play, reveal);
        var folderCategory = CreateCategory(FolderCategory, openFolder);
        return Msg(Class("NSSet"), Sel("setWithArray:"), NSArray(fileCategory, folderCategory));
    }

    private static IntPtr CreateAction(string id, string title) =>
        Msg(Class("UNNotificationAction"), Sel("actionWithIdentifier:title:options:"), Str(id), Str(title), (nuint)0);

    private static IntPtr CreateCategory(string id, params IntPtr[] actions) =>
        Msg(Class("UNNotificationCategory"), Sel("categoryWithIdentifier:actions:intentIdentifiers:options:"), Str(id), NSArray(actions), NSArray(), (nuint)0);

    private static IntPtr CreateDelegate()
    {
        var cls = objc_allocateClassPair(Class("NSObject"), "OnionMediaNotificationDelegate", 0);
        class_addMethod(cls, Sel("userNotificationCenter:didReceiveNotificationResponse:withCompletionHandler:"),
            Marshal.GetFunctionPointerForDelegate(ResponseHandler), "v@:@@@");
        class_addMethod(cls, Sel("userNotificationCenter:willPresentNotification:withCompletionHandler:"),
            Marshal.GetFunctionPointerForDelegate(WillPresentHandler), "v@:@@@");
        var protocol = objc_getProtocol("UNUserNotificationCenterDelegate");
        if (protocol != IntPtr.Zero) class_addProtocol(cls, protocol);
        objc_registerClassPair(cls);
        return Msg(Msg(cls, Sel("alloc")), Sel("init"));
    }

    private static void OnResponseReceived(IntPtr self, IntPtr cmd, IntPtr center, IntPtr response, IntPtr completionHandler)
    {
        try
        {
            var actionId = ToManaged(Msg(response, Sel("actionIdentifier")));
            var userInfo = Msg(Msg(Msg(Msg(response, Sel("notification")), Sel("request")), Sel("content")), Sel("userInfo"));
            var path = ToManaged(Msg(userInfo, Sel("objectForKey:"), Str("path")));
            if (actionId is not null) ActionInvoked?.Invoke(actionId, path);
        }
        catch { }
        finally
        {
            Marshal.GetDelegateForFunctionPointer<Completion>(BlockInvoke(completionHandler))(completionHandler);
        }
    }

    // Without this, macOS suppresses banners while the app is in the foreground.
    private static void OnWillPresent(IntPtr self, IntPtr cmd, IntPtr center, IntPtr notification, IntPtr completionHandler) =>
        Marshal.GetDelegateForFunctionPointer<CompletionWithOptions>(BlockInvoke(completionHandler))(completionHandler, PresentBanner | PresentList);

    private static void OnAuthorizationDone(IntPtr block, byte granted, IntPtr error) =>
        Debug.WriteLine($"Notification authorization granted: {granted != 0}{Describe(error)}");

    private static void OnAddRequestDone(IntPtr block, IntPtr error)
    {
        if (error != IntPtr.Zero) Debug.WriteLine("Notification could not be shown" + Describe(error));
    }

    private static string Describe(IntPtr error) =>
        error == IntPtr.Zero ? string.Empty : " - " + ToManaged(Msg(error, Sel("localizedDescription")));

    // Layout of an Objective-C block: isa, flags, reserved, invoke, descriptor.
    private static IntPtr BlockInvoke(IntPtr block) => Marshal.ReadIntPtr(block, 16);

    private static IntPtr CreateGlobalBlock(IntPtr invoke)
    {
        const int blockIsGlobal = 1 << 28;
        var descriptor = Marshal.AllocHGlobal(16);
        Marshal.WriteInt64(descriptor, 0, 0);
        Marshal.WriteInt64(descriptor, 8, 32);
        var block = Marshal.AllocHGlobal(32);
        Marshal.WriteIntPtr(block, 0, NativeLibrary.GetExport(NativeLibrary.Load("/usr/lib/libSystem.B.dylib"), "_NSConcreteGlobalBlock"));
        Marshal.WriteInt32(block, 8, blockIsGlobal);
        Marshal.WriteInt32(block, 12, 0);
        Marshal.WriteIntPtr(block, 16, invoke);
        Marshal.WriteIntPtr(block, 24, descriptor);
        return block;
    }

    private static IntPtr Str(string value)
    {
        var utf8 = Marshal.StringToCoTaskMemUTF8(value);
        try { return Msg(Class("NSString"), Sel("stringWithUTF8String:"), utf8); }
        finally { Marshal.FreeCoTaskMem(utf8); }
    }

    private static string? ToManaged(IntPtr nsString) =>
        nsString == IntPtr.Zero ? null : Marshal.PtrToStringUTF8(Msg(nsString, Sel("UTF8String")));

    private static IntPtr NSArray(params IntPtr[] items)
    {
        var buffer = Marshal.AllocHGlobal(Math.Max(items.Length, 1) * IntPtr.Size);
        try
        {
            Marshal.Copy(items, 0, buffer, items.Length);
            return Msg(Class("NSArray"), Sel("arrayWithObjects:count:"), buffer, (nuint)items.Length);
        }
        finally { Marshal.FreeHGlobal(buffer); }
    }

    private static IntPtr Class(string name) => objc_getClass(name);
    private static IntPtr Sel(string name) => sel_registerName(name);

    private const string ObjC = "/usr/lib/libobjc.A.dylib";

    [DllImport(ObjC)] private static extern IntPtr objc_getClass(string name);
    [DllImport(ObjC)] private static extern IntPtr objc_getProtocol(string name);
    [DllImport(ObjC)] private static extern IntPtr sel_registerName(string name);
    [DllImport(ObjC)] private static extern IntPtr objc_allocateClassPair(IntPtr superclass, string name, nuint extraBytes);
    [DllImport(ObjC)] private static extern void objc_registerClassPair(IntPtr cls);
    [DllImport(ObjC)] private static extern byte class_addMethod(IntPtr cls, IntPtr selector, IntPtr imp, string types);
    [DllImport(ObjC)] private static extern byte class_addProtocol(IntPtr cls, IntPtr protocol);

    [DllImport(ObjC, EntryPoint = "objc_msgSend")] private static extern IntPtr Msg(IntPtr self, IntPtr sel);
    [DllImport(ObjC, EntryPoint = "objc_msgSend")] private static extern IntPtr Msg(IntPtr self, IntPtr sel, IntPtr a);
    [DllImport(ObjC, EntryPoint = "objc_msgSend")] private static extern IntPtr Msg(IntPtr self, IntPtr sel, IntPtr a, IntPtr b);
    [DllImport(ObjC, EntryPoint = "objc_msgSend")] private static extern IntPtr Msg(IntPtr self, IntPtr sel, IntPtr a, IntPtr b, IntPtr c);
    [DllImport(ObjC, EntryPoint = "objc_msgSend")] private static extern IntPtr Msg(IntPtr self, IntPtr sel, IntPtr a, nuint b);
    [DllImport(ObjC, EntryPoint = "objc_msgSend")] private static extern IntPtr Msg(IntPtr self, IntPtr sel, nuint a, IntPtr b);
    [DllImport(ObjC, EntryPoint = "objc_msgSend")] private static extern IntPtr Msg(IntPtr self, IntPtr sel, IntPtr a, IntPtr b, nuint c);
    [DllImport(ObjC, EntryPoint = "objc_msgSend")] private static extern IntPtr Msg(IntPtr self, IntPtr sel, IntPtr a, IntPtr b, IntPtr c, nuint d);
}
#endif
