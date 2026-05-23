using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace FlowChartApp;

public partial class BlockControl : UserControl
{
    private static readonly SolidColorBrush DefaultBorder  = new(Color.FromRgb(0x2C, 0x5F, 0x8A));
    private static readonly SolidColorBrush SelectedBorder = new(Colors.Orange);
    private static readonly SolidColorBrush SourceBorder   = new(Color.FromRgb(0x00, 0xCC, 0x55));

    public BlockControl()
    {
        InitializeComponent();

        LabelEditor.LostFocus += (_, _) => StopEditing();
        LabelEditor.KeyDown += (_, e) =>
        {
            if (e.Key is Key.Enter or Key.Escape)
                StopEditing();
        };
    }

    public string BlockLabel
    {
        get => LabelText.Text;
        set => LabelText.Text = value;
    }

    private bool _isSelected;
    public bool IsSelected
    {
        get => _isSelected;
        set { _isSelected = value; RefreshBorder(); }
    }

    private bool _isConnectSource;
    public bool IsConnectSource
    {
        get => _isConnectSource;
        set { _isConnectSource = value; RefreshBorder(); }
    }

    private void RefreshBorder()
    {
        BlockBorder.BorderBrush     = _isConnectSource ? SourceBorder
                                    : _isSelected      ? SelectedBorder
                                    :                    DefaultBorder;
        BlockBorder.BorderThickness = (_isSelected || _isConnectSource)
                                    ? new Thickness(3)
                                    : new Thickness(2);
    }

    public void StartEditing()
    {
        LabelEditor.Text = LabelText.Text;
        LabelText.Visibility   = Visibility.Collapsed;
        LabelEditor.Visibility = Visibility.Visible;
        LabelEditor.Focus();
        LabelEditor.SelectAll();
    }

    private void StopEditing()
    {
        if (LabelEditor.Visibility != Visibility.Visible) return;
        var text = LabelEditor.Text.Trim();
        LabelText.Text         = text.Length > 0 ? text : "Block";
        LabelEditor.Visibility = Visibility.Collapsed;
        LabelText.Visibility   = Visibility.Visible;
    }
}
