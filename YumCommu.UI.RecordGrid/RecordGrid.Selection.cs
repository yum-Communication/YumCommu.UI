using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using System;
using Windows.UI;

namespace YumCommu.UI;

/// <summary>選択の単位。</summary>
public enum RecordGridSelectionMode { Row, Cell }

/// <summary>選択されたセルの表示位置。</summary>
/// <param name="RowIndex">表示行番号</param>
/// <param name="ColumnIndex">列番号</param>
public readonly record struct RecordGridCell(int RowIndex, int ColumnIndex);

public sealed partial class RecordGrid {
	private int _selectedRowIndex = -1;
	private int _selectedColumnIndex = -1;

	/// <summary>選択単位。既定値は行単位。</summary>
	public RecordGridSelectionMode SelectionMode {
		get => (RecordGridSelectionMode)GetValue(SelectionModeProperty);
		set => SetValue(SelectionModeProperty, value);
	}

	/// <summary>選択単位の依存関係プロパティ。</summary>
	public static readonly DependencyProperty SelectionModeProperty = DependencyProperty.Register(nameof(SelectionMode), typeof(RecordGridSelectionMode), typeof(RecordGrid), new PropertyMetadata(RecordGridSelectionMode.Row, OnSelectionModeChanged));

	/// <summary>選択行の表示番号。未選択なら -1。</summary>
	public int SelectedRowIndex => _selectedRowIndex;

	/// <summary>選択行のオブジェクト。未選択なら null。</summary>
	public object? SelectedRecord => _selectedRowIndex < 0 ? null : _view.GetRecord(_selectedRowIndex);

	/// <summary>選択セル。行単位または未選択なら null。</summary>
	public RecordGridCell? SelectedCell => _selectedRowIndex < 0 || SelectionMode != RecordGridSelectionMode.Cell ? null : new RecordGridCell(_selectedRowIndex, _selectedColumnIndex);

	/// <summary>選択箇所の背景色。</summary>
	public Brush SelectionBackground {
		get => (Brush)GetValue(SelectionBackgroundProperty);
		set => SetValue(SelectionBackgroundProperty, value);
	}

	/// <summary>選択箇所の背景色の依存関係プロパティ。</summary>
	public static readonly DependencyProperty SelectionBackgroundProperty = DependencyProperty.Register(nameof(SelectionBackground), typeof(Brush), typeof(RecordGrid), new PropertyMetadata(new SolidColorBrush(Color.FromArgb(0xFF, 0x33, 0x66, 0xCC)), OnSelectionColorChanged));

	/// <summary>選択箇所の文字色。</summary>
	public Brush SelectionForeground {
		get => (Brush)GetValue(SelectionForegroundProperty);
		set => SetValue(SelectionForegroundProperty, value);
	}

	/// <summary>選択箇所の文字色の依存関係プロパティ。</summary>
	public static readonly DependencyProperty SelectionForegroundProperty = DependencyProperty.Register(nameof(SelectionForeground), typeof(Brush), typeof(RecordGrid), new PropertyMetadata(new SolidColorBrush(Colors.White), OnSelectionColorChanged));

	/// <summary>選択状態が変化したときに発生する。</summary>
	public event EventHandler? SelectionChanged;

	/// <summary>指定した表示行またはセルを選択する。</summary>
	/// <param name="rowIndex">表示行番号</param>
	/// <param name="columnIndex">セル選択時の列番号</param>
	public void Select(int rowIndex, int columnIndex = 0) {
		if (rowIndex < 0 || rowIndex >= _view.Count) throw new ArgumentOutOfRangeException(nameof(rowIndex));
		if (SelectionMode == RecordGridSelectionMode.Cell && (columnIndex < 0 || columnIndex >= Columns.Count)) throw new ArgumentOutOfRangeException(nameof(columnIndex));
		SetSelection(rowIndex, SelectionMode == RecordGridSelectionMode.Cell ? columnIndex : -1);
	}

	/// <summary>選択を解除する。</summary>
	public void ClearSelection() => SetSelection(-1, -1);

	/// <summary>選択位置を更新する。</summary>
	private void SetSelection(int rowIndex, int columnIndex) {
		if (_selectedRowIndex == rowIndex && _selectedColumnIndex == columnIndex) return;
		_selectedRowIndex = rowIndex;
		_selectedColumnIndex = columnIndex;
		_canvas?.Invalidate();
		SelectionChanged?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>選択方式の変更時に選択を解除する。</summary>
	private static void OnSelectionModeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((RecordGrid)d).ClearSelection();

	/// <summary>選択色の変更時に再描画する。</summary>
	private static void OnSelectionColorChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((RecordGrid)d)._canvas?.Invalidate();

	/// <summary>一覧エリアのポインター操作で選択する。</summary>
	private void Canvas_PointerPressed(object sender, PointerRoutedEventArgs e) {
		if (_canvas is null || RowHeight <= 0) return;
		var point = e.GetCurrentPoint(_canvas).Position;
		RecordGridCell? cell = HitTestSelection(Columns, _view.Count, point.X, point.Y, _canvas.ActualHeight, HeaderHeight, RowHeight, HorizontalOffset, VerticalOffset);
		if (cell is null) return;
		SetSelection(cell.Value.RowIndex, SelectionMode == RecordGridSelectionMode.Cell ? cell.Value.ColumnIndex : -1);
	}

	/// <summary>表示座標にあるセルを求める。</summary>
	internal static RecordGridCell? HitTestSelection(System.Collections.Generic.IReadOnlyList<RecordGridColumn> columns, int rowCount, double pointX, double pointY, double canvasHeight, double headerHeight, double rowHeight, double horizontalOffset, double verticalOffset) {
		if (pointX < 0 || pointY < headerHeight || pointY >= canvasHeight || rowHeight <= 0) return null;
		int rowIndex = (int)Math.Floor((pointY - headerHeight + verticalOffset) / rowHeight);
		if (rowIndex < 0 || rowIndex >= rowCount) return null;
		double x = pointX + horizontalOffset;
		int columnIndex = -1;
		for (int i = 0; i < columns.Count; i++) {
			double width = columns[i].Width;
			x -= double.IsFinite(width) && width > 0 ? width : DefaultColumnWidth;
			if (x < 0) { columnIndex = i; break; }
		}
		return columnIndex < 0 ? null : new RecordGridCell(rowIndex, columnIndex);
	}
}
