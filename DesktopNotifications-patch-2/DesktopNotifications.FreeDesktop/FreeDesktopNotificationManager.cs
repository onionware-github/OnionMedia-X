using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Tmds.DBus.Protocol;

namespace DesktopNotifications.FreeDesktop
{
    public class FreeDesktopNotificationManager : INotificationManager, IDisposable
    {
        private readonly FreeDesktopApplicationContext _appContext;
        private const string NotificationsService = "org.freedesktop.Notifications";

        private const string NotificationsPath = "/org/freedesktop/Notifications";
        private readonly Dictionary<uint, Notification> _activeNotifications;
        private DBusConnection? _connection;
        private IDisposable? _notificationActionSubscription;
        private IDisposable? _notificationCloseSubscription;

        /// <summary>
        /// 
        /// </summary>
        /// <param name="appContext"></param>
        public FreeDesktopNotificationManager(FreeDesktopApplicationContext? appContext = null)
        {
            _appContext = appContext ?? FreeDesktopApplicationContext.FromCurrentProcess();
            _activeNotifications = new Dictionary<uint, Notification>();
        }

        public void Dispose()
        {
            _notificationActionSubscription?.Dispose();
            _notificationCloseSubscription?.Dispose();
        }

        public event EventHandler<NotificationActivatedEventArgs>? NotificationActivated;
        public event EventHandler<NotificationDismissedEventArgs>? NotificationDismissed;

        public string? LaunchActionId { get; }

        public async Task Initialize()
        {
            _connection = DBusConnection.Session;

            await _connection.ConnectAsync().ConfigureAwait(false);

            _notificationActionSubscription = await _connection.WatchSignalAsync(
                NotificationsService, NotificationsPath, NotificationsService, "ActionInvoked",
                (Message message, object? _) =>
                {
                    var reader = message.GetBodyReader();
                    return (id: reader.ReadUInt32(), actionKey: reader.ReadString());
                },
                (Exception? ex, (uint id, string actionKey) e) =>
                {
                    if (ex == null) OnNotificationActionInvoked(e);
                },
                null, false, ObserverFlags.None).ConfigureAwait(false);

            _notificationCloseSubscription = await _connection.WatchSignalAsync(
                NotificationsService, NotificationsPath, NotificationsService, "NotificationClosed",
                (Message message, object? _) =>
                {
                    var reader = message.GetBodyReader();
                    return (id: reader.ReadUInt32(), reason: reader.ReadUInt32());
                },
                (Exception? ex, (uint id, uint reason) e) =>
                {
                    if (ex == null) OnNotificationClosed(e);
                },
                null, false, ObserverFlags.None).ConfigureAwait(false);
        }

        public async Task ShowNotification(Notification notification, DateTimeOffset? expirationTime = null)
        {
            if (_connection == null)
            {
                throw new InvalidOperationException("Not connected. Call Initialize() first.");
            }

            if (expirationTime < DateTimeOffset.Now)
            {
                throw new ArgumentException(nameof(expirationTime));
            }

            var duration = expirationTime - DateTimeOffset.Now;
            var actions = GenerateActions(notification).ToArray();

            var title = notification.Title ?? throw new ArgumentException();
            var body = notification.Body ?? throw new ArgumentException();
            var appName = _appContext.Name;
            var appIcon = _appContext.AppIcon ?? string.Empty;
            var timeout = duration?.Milliseconds ?? 0;
            var connection = _connection;

            MessageBuffer CreateMessage()
            {
                var writer = connection.GetMessageWriter();
                writer.WriteMethodCallHeader(
                    destination: NotificationsService,
                    path: NotificationsPath,
                    @interface: NotificationsService,
                    signature: "susssasa{sv}i",
                    member: "Notify");
                writer.WriteString(appName);
                writer.WriteUInt32(0);
                writer.WriteString(appIcon);
                writer.WriteString(title);
                writer.WriteString(body);

                var arrayStart = writer.WriteArrayStart(DBusType.String);
                foreach (var action in actions)
                    writer.WriteString(action);
                writer.WriteArrayEnd(arrayStart);

                var dictStart = writer.WriteDictionaryStart();
                writer.WriteDictionaryEntryStart();
                writer.WriteString("urgency");
                writer.WriteVariantByte(1);
                writer.WriteDictionaryEnd(dictStart);

                writer.WriteInt32(timeout);
                return writer.CreateMessage();
            }

            var id = await connection.CallMethodAsync(
                CreateMessage(),
                (Message m, object? _) => m.GetBodyReader().ReadUInt32()).ConfigureAwait(false);

            _activeNotifications[id] = notification;
        }

        public async Task ScheduleNotification(
            Notification notification,
            DateTimeOffset deliveryTime,
            DateTimeOffset? expirationTime = null)
        {
            if (deliveryTime < DateTimeOffset.Now || deliveryTime > expirationTime)
            {
                throw new ArgumentException(nameof(deliveryTime));
            }

            //Note: We could consider spawning some daemon that sends the notification at the specified time.
            //For now we only allow to schedule notifications while the application is running.
            await Task.Delay(deliveryTime - DateTimeOffset.Now);

            await ShowNotification(notification, expirationTime);
        }

        private static IEnumerable<string> GenerateActions(Notification notification)
        {
            foreach (var (title, actionId) in notification.Buttons)
            {
                yield return actionId;
                yield return title;
            }
        }

        private static NotificationDismissReason GetReason(uint reason)
        {
            return reason switch
            {
                1 => NotificationDismissReason.Expired,
                2 => NotificationDismissReason.User,
                3 => NotificationDismissReason.Application,
                _ => throw new ArgumentOutOfRangeException()
            };
        }

        private void OnNotificationClosed((uint id, uint reason) @event)
        {
            if (!_activeNotifications.TryGetValue(@event.id, out var notification)) return;
            
            _activeNotifications.Remove(@event.id);

            //TODO: Not sure why but it calls this event twice sometimes
            //In this case the notification has already been removed from the dict.
            if (notification == null)
            {
                return;
            }
      
            var dismissReason = GetReason(@event.reason);

            NotificationDismissed?.Invoke(this,
                new NotificationDismissedEventArgs(notification, dismissReason));
        }

        private void OnNotificationActionInvoked((uint id, string actionKey) @event)
        {
            if (!_activeNotifications.TryGetValue(@event.id, out var notification) || notification is null) return;

            NotificationActivated?.Invoke(this,
                new NotificationActivatedEventArgs(notification, @event.actionKey));
            _activeNotifications.Remove(@event.id);
        }
    }
}
