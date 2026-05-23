using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace FlowChartApp;

public partial class MainWindow : Window
{
    // ── State ────────────────────────────────────────────────────────────────
    private readonly List<BlockControl>    _blocks  = [];
    private readonly List<ConnectionArrow> _arrows  = [];

    private bool          _connectMode;
    private BlockControl? _connectSource;
    private Line?         _tempLine;

    private BlockControl? _dragging;
    private Point         _dragOffset;
    private BlockControl? _selected;

    private int           _blockCount = 1;
    private readonly Random _rng = new();

    // ── Init ─────────────────────────────────────────────────────────────────
    public MainWindow() => InitializeComponent();

    // ── Toolbar handlers ─────────────────────────────────────────────────────
    private void BtnAddBlock_Click(object sender, RoutedEventArgs e) => AddBlock();

    private void BtnConnect_Checked(object sender, RoutedEventArgs e)
    {
        _connectMode       = true;
        FlowCanvas.Cursor  = Cursors.Cross;
        ModeLabel.Text     = "Mode: Connect";
        Select(null);
        SetStatus("Connect mode — click the SOURCE block, then click the TARGET block.");
    }

    private void BtnConnect_Unchecked(object sender, RoutedEventArgs e)
    {
        _connectMode      = false;
        FlowCanvas.Cursor = Cursors.Arrow;
        ModeLabel.Text    = "Mode: Move";
        CancelConnect();
        SetStatus("Move mode — drag blocks to reposition them.");
    }

    private void BtnDelete_Click(object sender, RoutedEventArgs e)
    {
        if (_selected == null) return;

        // Remove all arrows that touch this block
        var dying = _arrows.Where(a => a.Involves(_selected)).ToList();
        foreach (var a in dying) { a.Remove(); _arrows.Remove(a); }

        FlowCanvas.Children.Remove(_selected);
        _blocks.Remove(_selected);
        _selected = null;
        BtnDelete.IsEnabled = false;
        UpdateStatus();
    }

    private void BtnClear_Click(object sender, RoutedEventArgs e)
    {
        if (MessageBox.Show("Clear the entire flowchart?", "Confirm",
                MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;

        CancelConnect();
        foreach (var a in _arrows) a.Remove();
        _arrows.Clear();
        foreach (var b in _blocks) FlowCanvas.Children.Remove(b);
        _blocks.Clear();
        _selected   = null;
        _blockCount = 1;
        BtnDelete.IsEnabled = false;
        UpdateStatus();
    }

    // ── Block interaction ────────────────────────────────────────────────────
    private BlockControl AddBlock(double? x = null, double? y = null)
    {
        var block = new BlockControl { BlockLabel = $"Block {_blockCount++}" };

        double left = x ?? _rng.NextDouble() * 500 + 80;
        double top  = y ?? _rng.NextDouble() * 380 + 80;
        Canvas.SetLeft(block, left);
        Canvas.SetTop(block, top);
        Panel.SetZIndex(block, 10);

        block.MouseLeftButtonDown += Block_MouseLeftButtonDown;
        block.MouseMove           += Block_MouseMove;
        block.MouseLeftButtonUp   += Block_MouseLeftButtonUp;
        block.MouseDoubleClick    += Block_DoubleClick;

        FlowCanvas.Children.Add(block);
        _blocks.Add(block);

        Select(block);
        UpdateStatus();
        return block;
    }

    private void Block_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        var block = (BlockControl)sender;

        if (_connectMode)
        {
            if (_connectSource == null)
            {
                // Set this block as the source
                _connectSource = block;
                _connectSource.IsConnectSource = true;

                double cx = Canvas.GetLeft(block) + block.Width  / 2;
                double cy = Canvas.GetTop(block)  + block.Height / 2;
                _tempLine = new Line
                {
                    X1 = cx, Y1 = cy, X2 = cx, Y2 = cy,
                    Stroke          = Brushes.OrangeRed,
                    StrokeThickness = 2,
                    StrokeDashArray = new DoubleCollection { 6, 3 },
                    IsHitTestVisible = false,
                };
                Panel.SetZIndex(_tempLine, 5);
                FlowCanvas.Children.Add(_tempLine);

                SetStatus("Connect mode — now click the TARGET block to complete the connection.");
            }
            else if (block != _connectSource)
            {
                // Complete the connection (no duplicate check)
                bool exists = _arrows.Any(a => a.Source == _connectSource && a.Target == block);
                if (!exists)
                {
                    var arrow = new ConnectionArrow(FlowCanvas, _connectSource, block);
                    _arrows.Add(arrow);
                }
                CancelConnect();
                UpdateStatus();
                SetStatus("Connection created. Click another SOURCE block to connect again.");
            }
            // Clicking the source block again does nothing
        }
        else
        {
            // Move mode: select + prepare drag
            Select(block);
            _dragging   = block;
            _dragOffset = e.GetPosition(block);
            block.CaptureMouse();
        }

        e.Handled = true;
    }

    private void Block_MouseMove(object sender, MouseEventArgs e)
    {
        if (_dragging == null || sender != _dragging) return;

        var pos     = e.GetPosition(FlowCanvas);
        double newL = Math.Max(0, Math.Min(FlowCanvas.Width  - _dragging.Width,  pos.X - _dragOffset.X));
        double newT = Math.Max(0, Math.Min(FlowCanvas.Height - _dragging.Height, pos.Y - _dragOffset.Y));

        Canvas.SetLeft(_dragging, newL);
        Canvas.SetTop(_dragging,  newT);

        // Keep all connected arrows in sync
        foreach (var a in _arrows.Where(a => a.Involves(_dragging)))
            a.Update();
    }

    private void Block_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (_dragging == null) return;
        _dragging.ReleaseMouseCapture();
        _dragging = null;
    }

    private void Block_DoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (_connectMode) return;
        ((BlockControl)sender).StartEditing();
        e.Handled = true;
    }

    // ── Canvas interaction ───────────────────────────────────────────────────
    private void Canvas_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (_connectMode && _connectSource != null)
        {
            CancelConnect();
            SetStatus("Connection cancelled. Click a block to start.");
        }
        else if (!_connectMode)
        {
            Select(null);
        }
    }

    private void Canvas_MouseMove(object sender, MouseEventArgs e)
    {
        if (_tempLine == null || _connectSource == null) return;
        var pos   = e.GetPosition(FlowCanvas);
        _tempLine.X2 = pos.X;
        _tempLine.Y2 = pos.Y;
    }

    // ── Helpers ──────────────────────────────────────────────────────────────
    private void Select(BlockControl? block)
    {
        if (_selected != null)
        {
            _selected.IsSelected = false;
            Panel.SetZIndex(_selected, 10);
            // Dim arrows connected to old selection
            foreach (var a in _arrows.Where(a => a.Involves(_selected)))
                a.SetHighlight(false);
        }

        _selected = block;

        if (_selected != null)
        {
            _selected.IsSelected = true;
            Panel.SetZIndex(_selected, 20); // bring to front
            // Highlight arrows connected to new selection
            foreach (var a in _arrows.Where(a => a.Involves(_selected)))
                a.SetHighlight(true);
        }

        BtnDelete.IsEnabled = block != null;
    }

    private void CancelConnect()
    {
        if (_connectSource != null)
        {
            _connectSource.IsConnectSource = false;
            _connectSource = null;
        }
        if (_tempLine != null)
        {
            FlowCanvas.Children.Remove(_tempLine);
            _tempLine = null;
        }
    }

    private void SetStatus(string text)    => StatusText.Text = text;
    private void UpdateStatus() =>
        SetStatus($"Blocks: {_blocks.Count}   Connections: {_arrows.Count}  ·  " +
                  "Double-click a block to rename it.");
}
