using Microsoft.UI.Input;
using Microsoft.UI.Xaml.Input;
using System;
using System.Collections.Generic;

namespace YumCommu.UI;

public sealed partial class RecordGrid {
	private const double ResizeHitTolerance = 5;
	private RecordGridColumn? _resizingColumn;
	private uint _resizingPointerId;
	private double _resizeStartX;
	private double _resizeStartWidth;
	private InputCursor? _previousCursor;
	private InputCursor? _resizeCursor;

	/// <summary>列幅変更用のポインターイベントを登録する。</summary>
	private void AttachColumnResize() {
		if (_canvas is null) return;
		_canvas.PointerPressed += Canvas_ResizePointerPressed;
		_canvas.PointerMoved += Canvas_ResizePointerMoved;
		_canvas.PointerReleased += Canvas_ResizePointerReleased;
		_canvas.PointerCaptureLost += Canvas_ResizePointerCaptureLost;
		_canvas.PointerExited += Canvas_ResizePointerExited;
	}

	/// <summary>列幅変更用のポインターイベントを解除する。</summary>
	private void DetachColumnResize() {
		if (_canvas is null) return;
		EndColumnResize();
		_canvas.PointerPressed -= Canvas_ResizePointerPressed;
		_canvas.PointerMoved -= Canvas_ResizePointerMoved;
		_canvas.PointerReleased -= Canvas_ResizePointerReleased;
		_canvas.PointerCaptureLost -= Canvas_ResizePointerCaptureLost;
		_canvas.PointerExited -= Canvas_ResizePointerExited;
	}

	/// <summary>表示中の列見出しの右境界を探す。</summary>
	/// <param name="columns">列定義</param>
	/// <param name="x">ポインターの横座標</param>
	/// <param name="y">ポインターの縦座標</param>
	/// <param name="headerHeight">見出しの高さ</param>
	/// <param name="horizontalOffset">横スクロール位置</param>
	/// <param name="viewportWidth">表示幅</param>
	/// <returns>境界の左側の列番号。該当しない場合は -1</returns>
	internal static int HitTestColumnBoundary(IReadOnlyList<RecordGridColumn> columns, double x, double y, double headerHeight, double horizontalOffset, double viewportWidth) {
		if (x < 0 || x >= viewportWidth || y < 0 || y >= headerHeight) return -1;
		foreach (HeaderCell cell in LayoutHeader(columns, horizontalOffset, viewportWidth)) {
			double right = cell.X + cell.Width;
			if (right >= 0 && right <= viewportWidth && Math.Abs(x - right) <= ResizeHitTolerance) return cell.ColumnIndex;
		}
		return -1;
	}

	/// <summary>ドラッグ量を最小幅に収めて列幅を計算する。</summary>
	/// <param name="startWidth">開始時の幅</param>
	/// <param name="delta">横方向の移動量</param>
	/// <param name="minWidth">列の最小幅</param>
	/// <returns>変更後の幅</returns>
	internal static double GetResizedWidth(double startWidth, double delta, double minWidth) {
		double minimum = double.IsFinite(minWidth) && minWidth > 0 ? minWidth : 1;
		return double.IsFinite(delta) ? Math.Max(minimum, startWidth + delta) : startWidth;
	}

	/// <summary>見出し境界の押下で列幅変更を開始する。</summary>
	private void Canvas_ResizePointerPressed(object sender, PointerRoutedEventArgs e) {
		if (_canvas is null || _resizingColumn is not null) return;
		var point = e.GetCurrentPoint(_canvas);
		if (!point.Properties.IsLeftButtonPressed) return;
		int index = HitTestColumnBoundary(Columns, point.Position.X, point.Position.Y, HeaderHeight, HorizontalOffset, _canvas.ActualWidth);
		if (index < 0 || !_canvas.CapturePointer(e.Pointer)) return;
		_resizingColumn = Columns[index];
		_resizingPointerId = e.Pointer.PointerId;
		_resizeStartX = point.Position.X;
		_resizeStartWidth = double.IsFinite(_resizingColumn.Width) && _resizingColumn.Width > 0 ? _resizingColumn.Width : DefaultColumnWidth;
		e.Handled = true;
	}

	/// <summary>ドラッグ中の幅と境界上のカーソルを更新する。</summary>
	private void Canvas_ResizePointerMoved(object sender, PointerRoutedEventArgs e) {
		if (_canvas is null) return;
		var point = e.GetCurrentPoint(_canvas);
		if (_resizingColumn is not null) {
			if (e.Pointer.PointerId != _resizingPointerId) return;
			_resizingColumn.Width = GetResizedWidth(_resizeStartWidth, point.Position.X - _resizeStartX, _resizingColumn.MinWidth);
			e.Handled = true;
			return;
		}
		bool onBoundary = HitTestColumnBoundary(Columns, point.Position.X, point.Position.Y, HeaderHeight, HorizontalOffset, _canvas.ActualWidth) >= 0;
		if (onBoundary && _resizeCursor is null) {
			_previousCursor = ProtectedCursor;
			_resizeCursor = InputSystemCursor.Create(InputSystemCursorShape.SizeWestEast);
			ProtectedCursor = _resizeCursor;
		}
		else if (!onBoundary) RestoreColumnCursor();
	}

	/// <summary>ポインターを離したら列幅変更を終了する。</summary>
	private void Canvas_ResizePointerReleased(object sender, PointerRoutedEventArgs e) {
		if (_resizingColumn is null || e.Pointer.PointerId != _resizingPointerId) return;
		EndColumnResize();
		e.Handled = true;
	}

	/// <summary>ポインター捕捉が失われたら列幅変更を終了する。</summary>
	private void Canvas_ResizePointerCaptureLost(object sender, PointerRoutedEventArgs e) => EndColumnResize();

	/// <summary>ポインターが見出しから出たときにカーソルを戻す。</summary>
	private void Canvas_ResizePointerExited(object sender, PointerRoutedEventArgs e) {
		if (_resizingColumn is null) RestoreColumnCursor();
	}

	/// <summary>列幅変更とポインター捕捉を終了する。</summary>
	private void EndColumnResize() {
		bool wasResizing = _resizingColumn is not null;
		_resizingColumn = null;
		_resizingPointerId = 0;
		if (wasResizing) _canvas?.ReleasePointerCaptures();
		RestoreColumnCursor();
	}

	/// <summary>列幅変更前のカーソルを復元する。</summary>
	private void RestoreColumnCursor() {
		if (_resizeCursor is null) return;
		ProtectedCursor = _previousCursor;
		_resizeCursor.Dispose();
		_resizeCursor = null;
		_previousCursor = null;
	}
}
