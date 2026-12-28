using YumCommu.UI;

namespace TestRecordGrid;

/// <summary>選択位置のテスト。</summary>
public class RecordGridSelectionTests {
    /// <summary>スクロール位置を加味して表示行と列を求める。</summary>
    [Fact]
    public void HitTestSelection_WithOffsets_ReturnsCell() {
        var columns = new[] { new RecordGridColumn { Width = 50 }, new RecordGridColumn { Width = 80 } };
        Assert.Equal(new RecordGridCell(2, 1), RecordGrid.HitTestSelection(columns, 5, 20, 35, 100, 20, 20, 40, 25));
    }

    /// <summary>ヘッダとデータ外の位置は選択しない。</summary>
    [Fact]
    public void HitTestSelection_OutsideData_ReturnsNull() {
        var columns = new[] { new RecordGridColumn { Width = 50 } };
        Assert.Null(RecordGrid.HitTestSelection(columns, 1, 10, 10, 100, 20, 20, 0, 0));
        Assert.Null(RecordGrid.HitTestSelection(columns, 1, 60, 30, 100, 20, 20, 0, 0));
        Assert.Null(RecordGrid.HitTestSelection(columns, 1, 10, 50, 100, 20, 20, 0, 0));
    }
}