using System.ComponentModel;
using Avalonia.Controls.Converters;
using Avalonia.Controls.Models;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data.Converters;
using Avalonia.Media;
using Avalonia.Styling;

namespace Avalonia.Controls
{
    public class TreeDataGridRows { }
    public class TreeDataGridColumns { }
    public abstract class TreeDataGridColumn { }

    public class TreeDataGrid : TemplatedControl
    {
        public static readonly DirectProperty<TreeDataGrid, TreeDataGridColumns> ColumnsProperty = D<TreeDataGrid, TreeDataGridColumns>(nameof(Columns));
        public static readonly DirectProperty<TreeDataGrid, TreeDataGridRows> RowsProperty = D<TreeDataGrid, TreeDataGridRows>(nameof(Rows));
        public static readonly DirectProperty<TreeDataGrid, TreeDataGridElementFactory> ElementFactoryProperty = D<TreeDataGrid, TreeDataGridElementFactory>(nameof(ElementFactory));
        public static readonly StyledProperty<ControlTheme> ColumnHeaderThemeProperty = AvaloniaProperty.Register<TreeDataGrid, ControlTheme>(nameof(ColumnHeaderTheme));
        public static readonly StyledProperty<bool> ShowColumnHeadersProperty = AvaloniaProperty.Register<TreeDataGrid, bool>(nameof(ShowColumnHeaders), true);

        public TreeDataGridColumns Columns => null!;
        public TreeDataGridRows Rows => null!;
        public TreeDataGridElementFactory ElementFactory => null!;
        public ControlTheme ColumnHeaderTheme { get => GetValue(ColumnHeaderThemeProperty); set => SetValue(ColumnHeaderThemeProperty, value); }
        public bool ShowColumnHeaders { get => GetValue(ShowColumnHeadersProperty); set => SetValue(ShowColumnHeadersProperty, value); }

        internal static DirectProperty<TOwner, TValue> D<TOwner, TValue>(string name) where TOwner : AvaloniaObject
            => AvaloniaProperty.RegisterDirect<TOwner, TValue>(name, _ => default!);
    }
}

namespace Avalonia.Controls.Models
{
    public interface ITreeDataGridRowModel { }
}

namespace Avalonia.Controls.Converters
{
    public class IndentConverter : IValueConverter
    {
        public static IndentConverter Instance { get; } = new();
        public object? Convert(object? value, System.Type targetType, object? parameter, System.Globalization.CultureInfo culture) => value;
        public object? ConvertBack(object? value, System.Type targetType, object? parameter, System.Globalization.CultureInfo culture) => value;
    }
}

namespace Avalonia.Controls.Primitives
{
    using static Avalonia.Controls.TreeDataGrid;

    public class TreeDataGridElementFactory { }

    public abstract class TreeDataGridPresenterBase<TItem> : TemplatedControl { }

    public class TreeDataGridCellsPresenter : TreeDataGridPresenterBase<object>
    {
        public static readonly DirectProperty<TreeDataGridCellsPresenter, TreeDataGridRows> RowsProperty = D<TreeDataGridCellsPresenter, TreeDataGridRows>("Rows");
        public TreeDataGridCellsPresenter() { }
    }

    public class TreeDataGridColumnHeadersPresenter : TreeDataGridPresenterBase<object>
    {
        public TreeDataGridColumnHeadersPresenter() { }
    }

    public class TreeDataGridRowsPresenter : TreeDataGridPresenterBase<object>
    {
        public static readonly DirectProperty<TreeDataGridRowsPresenter, TreeDataGridColumns> ColumnsProperty = D<TreeDataGridRowsPresenter, TreeDataGridColumns>("Columns");
        public TreeDataGridRowsPresenter() { }
    }

    public class TreeDataGridRow : TemplatedControl
    {
        public static readonly DirectProperty<TreeDataGridRow, TreeDataGridColumns> ColumnsProperty = D<TreeDataGridRow, TreeDataGridColumns>("Columns");
        public static readonly DirectProperty<TreeDataGridRow, TreeDataGridElementFactory> ElementFactoryProperty = D<TreeDataGridRow, TreeDataGridElementFactory>("ElementFactory");
        public static readonly DirectProperty<TreeDataGridRow, bool> IsSelectedProperty = D<TreeDataGridRow, bool>("IsSelected");
        public static readonly DirectProperty<TreeDataGridRow, TreeDataGridRows> RowsProperty = D<TreeDataGridRow, TreeDataGridRows>("Rows");
    }

    public class TreeDataGridColumnHeader : TemplatedControl
    {
        public static readonly DirectProperty<TreeDataGridColumnHeader, bool> CanUserResizeProperty = D<TreeDataGridColumnHeader, bool>("CanUserResize");
        public static readonly DirectProperty<TreeDataGridColumnHeader, object?> HeaderProperty = D<TreeDataGridColumnHeader, object?>("Header");
        public static readonly DirectProperty<TreeDataGridColumnHeader, ListSortDirection?> SortDirectionProperty = D<TreeDataGridColumnHeader, ListSortDirection?>("SortDirection");
    }

    public abstract class TreeDataGridCell : TemplatedControl
    {
        public static readonly DirectProperty<TreeDataGridCell, bool> IsSelectedProperty = D<TreeDataGridCell, bool>("IsSelected");
    }

    public class TreeDataGridCheckBoxCell : TreeDataGridCell
    {
        public static readonly DirectProperty<TreeDataGridCheckBoxCell, bool> IsReadOnlyProperty = D<TreeDataGridCheckBoxCell, bool>("IsReadOnly");
        public static readonly DirectProperty<TreeDataGridCheckBoxCell, bool> IsThreeStateProperty = D<TreeDataGridCheckBoxCell, bool>("IsThreeState");
        public static readonly DirectProperty<TreeDataGridCheckBoxCell, bool?> ValueProperty = D<TreeDataGridCheckBoxCell, bool?>("Value");
    }

    public class TreeDataGridExpanderCell : TreeDataGridCell
    {
        public static readonly DirectProperty<TreeDataGridExpanderCell, int> IndentProperty = D<TreeDataGridExpanderCell, int>("Indent");
        public static readonly DirectProperty<TreeDataGridExpanderCell, bool> IsExpandedProperty = D<TreeDataGridExpanderCell, bool>("IsExpanded");
        public static readonly DirectProperty<TreeDataGridExpanderCell, bool> ShowExpanderProperty = D<TreeDataGridExpanderCell, bool>("ShowExpander");
    }

    public class TreeDataGridTemplateCell : TreeDataGridCell
    {
        public static readonly DirectProperty<TreeDataGridTemplateCell, object?> ContentProperty = D<TreeDataGridTemplateCell, object?>("Content");
        public static readonly DirectProperty<TreeDataGridTemplateCell, IDataTemplate?> ContentTemplateProperty = D<TreeDataGridTemplateCell, IDataTemplate?>("ContentTemplate");
    }

    public class TreeDataGridTextCell : TreeDataGridCell
    {
        public static readonly DirectProperty<TreeDataGridTextCell, TextAlignment> TextAlignmentProperty = D<TreeDataGridTextCell, TextAlignment>("TextAlignment");
        public static readonly DirectProperty<TreeDataGridTextCell, TextTrimming?> TextTrimmingProperty = D<TreeDataGridTextCell, TextTrimming?>("TextTrimming");
        public static readonly DirectProperty<TreeDataGridTextCell, TextWrapping> TextWrappingProperty = D<TreeDataGridTextCell, TextWrapping>("TextWrapping");
        public static readonly DirectProperty<TreeDataGridTextCell, string?> ValueProperty = D<TreeDataGridTextCell, string?>("Value");
    }
}
