namespace Stone;
public enum StoneStatusType
{
    Empty,
    Black,
    White
}

public class StoneButtonStatus{
    public int x = 0;// x座標
    public int y = 0;// y座標
    
    public StoneStatusType stoneStatus = StoneStatusType.Empty;
    public StoneStatusType stoneNextStatus = StoneStatusType.Empty;
    public StoneButtonStatus(int x0, int y0, StoneStatusType stoneStatus0, StoneStatusType stoneNextStatus0)
    {
        x = x0;
        y = y0;
        stoneStatus = stoneStatus0;
        stoneNextStatus = stoneNextStatus0;
    }

    public override String ToString()
    {
        return $"{base.ToString()}\n" +
        $"x,y = {x},{y}\n" +
        $"stoneStatus = {stoneStatus}\n" +
        $"stoneNextStatus = {stoneNextStatus}\n";
    }
}

