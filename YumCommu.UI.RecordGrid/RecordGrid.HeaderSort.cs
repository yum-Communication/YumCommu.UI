using Microsoft.UI.Xaml.Input;
using System;
using System.Collections.Generic;
using System.ComponentModel;

namespace YumCommu.UI;

public sealed partial class RecordGrid {
	private const double HeaderClickTolerance = 5;
	private RecordGridColumn? _pressedHeaderColumn;
	private uint _pressedHeaderPointerId;
	private double _pressedHeaderX;
	private double _pressedHeaderY;

	/// <summary>列見出しのクリックイベントを登録する。</summary>
	private void AttachHeaderSort() {
		if (_canvas is null) return;
		_canvas.PointerPressed += Canvas_HeaderSortPointerPressed;
		_canvas.PointerMoved += Canvas_HeaderSortPointerMoved;
		_canvas.PointerReleased += Canvas_HeaderSortPointerReleased;
		_canvas.PointerCaptureLost += Canvas_HeaderSortPointerCaptureLost;
	}

	/// <summary>列見出しのクリックイベントを解除する。</summary>
	private void DetachHeaderSort() {
		if (_canvas is null) return;
		ClearPressedHeader();
		_canvas.PointerPressed -= Canvas_HeaderSortPointerPressed;
		_canvas.PointerMoved -= Canvas_HeaderSortPointerMoved;
		_canvas.PointerReleased -= Canvas_HeaderSortPointerReleased;
		_canvas.PointerCaptureLost -= Canvas_HeaderSortPointerCaptureLost;
	}

	/// <summary>列見出し内のクリック位置にある列を探す。</summary>
	/// <param name="columns">列定義</param>
	/// <param name="x">ポインターの横座標</param>
	/// <param name="y">ポインターの縦座標</param>
	/// <param name="headerHeight">見出しの高さ</param>
	/// <param name="horizontalOffset">横スクロール位置</param>
	/// <param name="viewportWidth">表示幅</param>
	/// <returns>列番号。境界や見出し外では -1</returns>
	internal static int HitTestHeaderColumn(IReadOnlyList<RecordGridColumn> columns, double x, double y, double headerHeight, double horizontalOffset, double viewportWidth) {
		if (HitTestColumnBoundary(columns, x, y, headerHeight, horizontalOffset, viewportWidth) >= 0) return -1;
		if (x < 0 || x >= viewportWidth || y < 0 || y >= headerHeight) return -1;
		foreach (HeaderCell cell in LayoutHeader(columns, horizontalOffset, viewportWidth)) {
			if (x >= cell.X && x < cell.X + cell.Width) return cell.ColumnIndex;
		}
		return -1;
	}

	/// <summary>クリックした列の次の並べ替え方向を求める。</summary>
	/// <param name="sortDescriptions">現在の並べ替え条件</param>
	/// <param name="column">クリックした列</param>
	/// <returns>次の方向</returns>
	internal static ListSortDirection GetNextSortDirection(IReadOnlyList<RecordGridSortDescription> sortDescriptions, RecordGridColumn column) {
		return sortDescriptions.Count > 0 && ReferenceEquals(sortDescriptions[0].Column, column) && sortDescriptions[0].Direction == ListSortDirection.Ascending
			? ListSortDirection.Descending : ListSortDirection.Ascending;
	}

	/// <summary>見出しの押下位置を記録する。</summary>
	private void Canvas_HeaderSortPointerPressed(object sender, PointerRoutedEventArgs e) {
		if (_canvas is null || e.Handled || _resizingColumn is not null) return;
		var point = e.GetCurrentPoint(_canvas);
		if (!point.Properties.IsLeftButtonPressed) return;
		int index = HitTestHeaderColumn(Columns, point.Position.X, point.Position.Y, HeaderHeight, HorizontalOffset, _canvas.ActualWidth);
		if (index < 0) return;
		_pressedHeaderColumn = Columns[index];
		_pressedHeaderPointerId = e.Pointer.PointerId;
		_pressedHeaderX = point.Position.X;
		_pressedHeaderY = point.Position.Y;
	}

	/// <summary>クリック範囲を超えて動いたら押下状態を解除する。</summary>
	private void Canvas_HeaderSortPointerMoved(object sender, PointerRoutedEventArgs e) {
		if (_canvas is null || _pressedHeaderColumn is null || e.Pointer.PointerId != _pressedHeaderPointerId) return;
		var position = e.GetCurrentPoint(_canvas).Position;
		if (Math.Abs(position.X - _pressedHeaderX) > HeaderClickTolerance || Math.Abs(position.Y - _pressedHeaderY) > HeaderClickTolerance) ClearPressedHeader();
	}

	/// <summary>同じ列の見出し内で離したら並べ替える。</summary>
	private void Canvas_HeaderSortPointerReleased(object sender, PointerRoutedEventArgs e) {
		if (_canvas is null || _pressedHeaderColumn is null || e.Pointer.PointerId != _pressedHeaderPointerId) return;
		RecordGridColumn column = _pressedHeaderColumn;
		var position = e.GetCurrentPoint(_canvas).Position;
		bool isClick = Math.Abs(position.X - _pressedHeaderX) <= HeaderClickTolerance && Math.Abs(position.Y - _pressedHeaderY) <= HeaderClickTolerance;
		int index = isClick ? HitTestHeaderColumn(Columns, position.X, position.Y, HeaderHeight, HorizontalOffset, _canvas.ActualWidth) : -1;
		ClearPressedHeader();
		if (index < 0 || !ReferenceEquals(Columns[index], column)) return;
		SortBy(column, GetNextSortDirection(SortDescriptions, column));
		e.Handled = true;
	}

	/// <summary>ポインター捕捉が失われたら押下状態を解除する。</summary>
	private void Canvas_HeaderSortPointerCaptureLost(object sender, PointerRoutedEventArgs e) => ClearPressedHeader();

	/// <summary>見出しの押下状態を解除する。</summary>
	private void ClearPressedHeader() {
		_pressedHeaderColumn = null;
		_pressedHeaderPointerId = 0;
	}
}
