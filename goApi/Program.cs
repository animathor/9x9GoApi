using System.Text.Json;
using System.Linq;
using Coord = (int x, int y);
var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

// 建立棋譜
GameRecord gameRecord = new GameRecord();
// gameRecord.PlayerIdOrder = [1,0];
// gameRecord.StonesCoords.Add([4,3]);
// gameRecord.StonesCoords.Add([3,4]);
// gameRecord.StonesCoords.Add([5,5]);
Game game = new Game(gameRecord);
// 測試有1人已登記
game.register(playerID: 1, wantedOrder:1, grabNum:15);
// 測試有2人已登記
game.register(playerID: 2, wantedOrder:0, grabNum:100);
Console.WriteLine(gameRecord);
// 測試規則
gameRecord.PlayerIdOrder = [2,1];
gameRecord.IsPlayer1Turn = true;
// 測試提子
gameRecord.StonesCoords.Add([6,6]);
gameRecord.StonesCoords.Add([5,6]);
gameRecord.StonesCoords.Add([5,7]);
gameRecord.StonesCoords.Add([4,7]);
gameRecord.StonesCoords.Add([4,6]);
gameRecord.StonesCoords.Add([6,7]);
// + 測試提子-邊
gameRecord.StonesCoords.Add([6,8]);
gameRecord.removedStoneIndexes.Add(2);
gameRecord.StonesCoords.Add([5,8]);

// 測試算地
// gameRecord.StonesCoords.Add([6,6]);
// gameRecord.StonesCoords.Add([2,6]);
// gameRecord.StonesCoords.Add([4,7]);
// gameRecord.StonesCoords.Add([2,2]);
// gameRecord.StonesCoords.Add([6,3]);
// gameRecord.StonesCoords.Add([4,1]);
// gameRecord.StonesCoords.Add([6,1]);
// gameRecord.StonesCoords.Add([4,3]);
// gameRecord.StonesCoords.Add([4,5]);
// gameRecord.StonesCoords.Add([3,5]);
// gameRecord.StonesCoords.Add([2,7]);
// gameRecord.StonesCoords.Add([1,7]);
// gameRecord.StonesCoords.Add([3,6]);
// gameRecord.StonesCoords.Add([1,5]);
// gameRecord.StonesCoords.Add([3,4]);
// gameRecord.StonesCoords.Add([2,5]);
// gameRecord.StonesCoords.Add([4,4]);
// gameRecord.StonesCoords.Add([5,3]);
// gameRecord.StonesCoords.Add([2,4]);
// gameRecord.StonesCoords.Add([1,4]);
// gameRecord.StonesCoords.Add([3,3]);
// gameRecord.StonesCoords.Add([2,3]);
// gameRecord.StonesCoords.Add([4,2]);
// gameRecord.StonesCoords.Add([5,2]);
// gameRecord.StonesCoords.Add([3,2]);
// gameRecord.StonesCoords.Add([3,1]);
// gameRecord.StonesCoords.Add([2,1]);
// gameRecord.StonesCoords.Add([1,1]);
// gameRecord.StonesCoords.Add([5,1]);
// gameRecord.StonesCoords.Add([5,4]);
// gameRecord.StonesCoords.Add([5,5]);
// gameRecord.StonesCoords.Add([6,4]);
// gameRecord.StonesCoords.Add([6,5]);
// gameRecord.StonesCoords.Add([6,2]);
// gameRecord.StonesCoords.Add([4,0]);
// gameRecord.StonesCoords.Add([2,0]);
// gameRecord.StonesCoords.Add([5,0]);
// gameRecord.StonesCoords.Add([7,3]);
// gameRecord.StonesCoords.Add([7,1]);
// gameRecord.StonesCoords.Add([7,2]);
// gameRecord.StonesCoords.Add([7,5]);
// gameRecord.StonesCoords.Add([8,1]);
// gameRecord.StonesCoords.Add([7,0]);
// gameRecord.StonesCoords.Add([7,4]);
// gameRecord.StonesCoords.Add([8,0]);
gameRecord.IsAnyoneResign = false;
// 棋手名冊
Dictionary<int, String> playerList = new Dictionary<int, string>
{
    [0] = "A",
    [1] = "B",
    [2] = "C",
    [3] = "D",
};

// 報到
app.MapPost("/player", async (HttpRequest request) =>
{
    Dictionary<int, String>? mapName_id = await request.ReadFromJsonAsync<Dictionary<int, String>>();
    bool isPlayerInList = false;
    if(mapName_id is Dictionary<int, String> && mapName_id.Count() > 0)
    {
        KeyValuePair<int, String> pair = Enumerable.First(mapName_id);
        isPlayerInList = playerList.ContainsKey(pair.Key) && playerList[pair.Key] == pair.Value;
    }
    return Results.Json<bool>(data:isPlayerInList);    
    
}).WithName("PostPlayer");


// 登記先後意願
app.MapPut("/gameRecord/order", async (HttpRequest request) =>
{
    Dictionary<String, int>? data = await request.ReadFromJsonAsync<Dictionary<String, int>>();
    if(data is Dictionary<String, int>) {
        try
        {
            game.register(data["playerID"],data["wantedOrder"],data["grabNum"]);
        } catch (Exception e){
            Console.WriteLine(e.Message);
            return Results.InternalServerError();
        }

        String msg = (game.isReady) ? "準備好了" : "等待人數湊齊";
        Console.WriteLine(msg);
        return Results.Json<bool>(data:game.isReady, contentType:"application/json charset=utf-8");
    }
    else return Results.BadRequest("No order data");
}).WithName("PutOrder");



// 取得棋譜
app.MapGet("/gameRecord", async (HttpRequest request) => {
    if (game.isReady)
    {
        int playerStageNum = await request.ReadFromJsonAsync<int>();
        return gameRecord.GetUpdate(game.isReady, playerStageNum);    

    } else
    {
        return Results.Ok("等待人數湊齊");
    }
})
.WithName("GetGameRecord");

// 下子
app.MapPut("/gameRecord/stone", async (HttpRequest request) =>
{
    if (game.isReady)
    {
        Dictionary<String, int>? mapName_int = await request.ReadFromJsonAsync<Dictionary<String, int>>();
        if(mapName_int is Dictionary<String, int>) return gameRecord.SetStone(mapName_int["x"], mapName_int["y"], mapName_int["stoneStatus"], mapName_int["stoneNextStatus"]);
        else return Results.BadRequest("No StoneButtonStatus");
    }else
    {
        return Results.Ok("等待人數湊齊");
    }
}).WithName("PutStone");

// 投子
app.MapPost("/gameRecord/resign", async (HttpRequest request) =>
{
    if (game.isReady)
    {
        bool isPlayer1 = await request.ReadFromJsonAsync<bool>();
        if (game.setOver(isPlayer1))
        {
            return Results.Ok("棋局結束");    
        }else{
            return Results.Ok("還未輪到你");    
        }
        
    }else
    {
        return Results.Ok("等待人數湊齊");
    }
}).WithName("PostResign");

app.Run();

public class GameRecord
{
    public int[] PlayerIdOrder { get; set; }  = [0,1];// 棋手先後
    public bool IsPlayer1Turn { get; set; } = true;// 現在是換第一位下嗎?
    public List<int[]> StonesCoords { get; set; } = new List<int[]>(45);// 棋子座標紀錄
    public List<int> removedStoneIndexes = new List<int>(45);//對應座標紀錄index的提子
    public bool IsAnyoneResign { get; set; } = false;// 有人投子了嗎?

    public override String ToString()
    {
        char[] charsToTrim = [','];
        Func<int[], String> combine =
         (array) => Enumerable.Aggregate<int,String,String>(array,"", (totol, next)=>totol + $"{next},",(s)=>s).TrimEnd(charsToTrim);
        Func<List<int>, String> combineList =
         (list) => Enumerable.Aggregate<int,String,String>(list,"", (totol, next)=>totol + $"{next},",(s)=>s).TrimEnd(charsToTrim);
        Func<List<int[]>, String> combineListArray =
         (list) => Enumerable.Aggregate<int[],String,String>(list,"", (totol, next)=>totol + $"({combine(next)}),",(s)=>s).TrimEnd(charsToTrim);
        return $"{base.ToString()}\n" +
        $"PlayerIdOrder = {combine(PlayerIdOrder)}\n" +
        $"IsPlayer1Turn = {IsPlayer1Turn}\n" +
        $"StonesCoords = {combineListArray(StonesCoords)}\n" +
        $"removedStoneIndexes = {combineList(removedStoneIndexes)}\n" +
        $"IsAnyoneResign = {IsAnyoneResign}\n\n";
    }
    public String getStonesCoordsString()
    {
        Func<int[], String> combine =
         (array) => Enumerable.Aggregate<int,String,String>(array,"", (totol, next)=>totol + $"{next},",(s)=>s.TrimEnd());
        Func<List<int[]>, String> combineList =
         (list) => Enumerable.Aggregate<int[],String,String>(list,"", (totol, next)=>totol + $"({combine(next)}),",(s)=>s.TrimEnd());
         return $"StonesCoords = {combineList(StonesCoords)}\n";
    }
    public bool IsMyTurn(bool isPlayer1)
    {
        return isPlayer1 == IsPlayer1Turn;
    }
    public IResult GetUpdate(bool isGameReady, int playerStageNum)
    {
        // 不管是不是當回合都要給譜
        // 有狀態改變才須給
        CanIUpdateTheStage playerStage = (CanIUpdateTheStage) playerStageNum;
        bool isStillPlayer1Turn = playerStage == CanIUpdateTheStage.Player1Turn;
        bool isRefreshPage = playerStage == CanIUpdateTheStage.RefreshPage;

        bool isStart = isGameReady && StonesCoords.Count == 0;
        bool isSwitchTurn = isStillPlayer1Turn == !IsPlayer1Turn;
        bool isStateChange = isStart || isSwitchTurn || isRefreshPage || IsAnyoneResign;
        if (isStateChange)
        {
            Console.WriteLine("GetUpdate");
            Console.WriteLine("isStart = {0} || isSwitchTurn = {1} || isRefreshPage = {2}\n", isStart , isSwitchTurn , isRefreshPage);
            JsonSerializerOptions includefields = new JsonSerializerOptions();
            includefields.IncludeFields = true;
            return Results.Json(data:this, options:includefields, contentType:"application/json charset=utf-8");
        } else
        {
            return Results.Ok("棋局無新進展，請稍後");
        }
    }
    private Coord getCoordFromArray(int[] array)
    {
        if(array.Count() < 2) throw new Exception("Empty array");
        Coord coord = (array[0], array[1]);// ValueTuple
        return coord;
    }
    private Dictionary<Coord,int> getMapLiberty()
    {
        Dictionary<Coord,int> mapCoordToLiberty = new(){};
       for (int i = 0; i < StonesCoords.Count(); i++)
        {
            if(removedStoneIndexes.Contains(i)) continue;// 提過子的紀錄跳過
            int[] stoneCoord = StonesCoords[i];
            Coord c = getCoordFromArray(stoneCoord);
            if (mapCoordToLiberty.ContainsKey(c))
            {
                if(mapCoordToLiberty[c] < 0) mapCoordToLiberty[c] += getNormalLibertyOf(c);
                // mapCoordToLiberty[c] -= 1;
            } else
            {
                mapCoordToLiberty[c] = getNormalLibertyOf(c);    
            }
           updateNeighborsLiberty(c, mapCoordToLiberty);
        }
        return mapCoordToLiberty;
    }
    private int getNormalLibertyOf(Coord c)
    {
        bool isBoundaryX = (c.x % 8 == 0);
        bool isBoundaryY = (c.y % 8 == 0);
        if (isBoundaryX && isBoundaryY)
        {
            return 2;    
        } else if (isBoundaryX || isBoundaryY)
        {
            return 3;    
        } else
        {
            return 4;    
        }
    }
    private void updateNeighborsLiberty(Coord c, Dictionary<Coord,int> mapCoordToLiberty)
    {
        int vx = 0;
        int vy = -1;
        for(int i = 0; i < 4; i++)
            {
                int dx = (i == 3 || i == 0) ? 1 : -1;
                int dy = (i == 0 || i == 1) ? 1 : -1;
                vx += dx;
                vy += dy;
                Coord neighborC = (c.x + vx, c.y +vy);
                if (mapCoordToLiberty.ContainsKey(neighborC))
                {
                    mapCoordToLiberty[neighborC] -= 1;
                } else
                {
                    // 相鄰無子，無須紀錄氣，但新子下下去，可直接算氣，所以還是計算緊氣量
                    mapCoordToLiberty[neighborC] = -1;
                }
            }
    }
    private Dictionary<Coord,bool> getMapIsBlackStone()
    {
        Dictionary<Coord, bool> mapCoordToIsBlackStone = new(){};
        for (int i = 0; i < StonesCoords.Count(); i++)
        {
            if(removedStoneIndexes.Contains(i)) continue;// 提過子的紀錄跳過
            int[] stoneCoord = StonesCoords[i];
            Coord c = getCoordFromArray(stoneCoord);
            mapCoordToIsBlackStone[c] = int.IsEvenInteger(i);
        }
        return mapCoordToIsBlackStone;
    }
    
    // 檢驗單一子氣盡的情形
    private bool isSurrounded(Coord c, bool isBlack, Dictionary<Coord,bool> mapCoordToIsBlackStone, Coord newC)
    {
        Func<int, bool> isOutOfRange = (int v) => v < 0 || v > 8;
        int vx = 0;
        int vy = -1;
        for(int i = 0; i < 4; i++)
        {
            int dx = (i == 3 || i == 0) ? 1 : -1;
            int dy = (i == 0 || i == 1) ? 1 : -1;
            vx += dx;
            vy += dy;
            int neighborX = c.x + vx;
            int neighborY = c.y + vy;
            if(neighborX == newC.x && neighborY == newC.y) continue;// 新下的子還未在紀錄裡，而且已經檢驗過不用驗
            if(isOutOfRange(neighborX) || isOutOfRange(neighborY)) continue;
            Coord neighborC = (neighborX, neighborY);
            bool isThereAStone = mapCoordToIsBlackStone.ContainsKey(neighborC);
            if (isThereAStone)
            {
                bool isNeighborBlack = mapCoordToIsBlackStone[neighborC];
                bool isSameColor = isBlack == isNeighborBlack;
                if(isSameColor) return false;
            } else
            {
                return false;
            }
        }
        return true;
    }
    private List<Coord> getSurroundedNeighbors(Coord newC, bool isBlack, Dictionary<Coord,int> mapCoordToLiberty, Dictionary<Coord,bool> mapCoordToIsBlackStone)
    {
        Func<int, bool> isOutOfRange = (int v) => v < 0 ||  v > 8;
        List<Coord> surroundedNeighbors = new(){};
        int vx = 0;
        int vy = -1;
        for(int i = 0; i < 4; i++)
        {
            int dx = (i == 3 || i == 0) ? 1 : -1;
            int dy = (i == 0 || i == 1) ? 1 : -1;
            vx += dx;
            vy += dy;
            int neighborX = newC.x + vx;
            int neighborY = newC.y + vy;
            if(isOutOfRange(neighborX) || isOutOfRange(neighborY)) continue;
            Coord neighborC = (neighborX, neighborY);
            bool isThereAStone = mapCoordToIsBlackStone.ContainsKey(neighborC);
            if (isThereAStone)
            {
                int libertyBefore = mapCoordToLiberty[neighborC];
                int libertyAfter = libertyBefore - 1;
                if(libertyAfter == 0)
                {
                    bool isNeighborBlack = mapCoordToIsBlackStone[neighborC];
                    bool isDifferentColor = isBlack != isNeighborBlack;
                    if (isDifferentColor)
                    {
                        // Check Simple case
                       if(isSurrounded(neighborC, isNeighborBlack, mapCoordToIsBlackStone, newC))
                        {
                            surroundedNeighbors.Add(neighborC);
                        }
                    }
                }    
            }
            
        }
        return surroundedNeighbors;
    }
    private void removeStone(int[] stoneCoordNew, bool isBlack)
    {
        // 檢查可提之子並記錄進 removedStoneIndexes
        Dictionary<Coord,int> mapCoordToLiberty = getMapLiberty();
        Dictionary<Coord,bool> mapCoordToIsBlackStone = getMapIsBlackStone();
        Coord newC = getCoordFromArray(stoneCoordNew);
        List<Coord> coordsToRemove = getSurroundedNeighbors(newC, isBlack, mapCoordToLiberty, mapCoordToIsBlackStone);
        foreach(Coord c in coordsToRemove)
        {
            // 找最後下在該位置的棋子index
            int index = StonesCoords.FindLastIndex((s)=>s[0] == c.x && s[1] == c.y);
            removedStoneIndexes.Add(index);
        }
    }

    private void doubleCheckIfItOnlyOneRequest()
    {
        // 假設輪流下，無Pass，無讓，則棋手先後下棋紀錄對應偶奇步數
        if(int.IsEvenInteger(StonesCoords.Count()) != IsPlayer1Turn)
        {
            throw new Exception("下過了，換人下");
        }
    }
    
    public IResult SetStone(int x, int y, int stoneStatusIndex, int stoneNextStatusIndex)
    {
        StoneStatusType stoneNextStatus = (StoneStatusType) stoneNextStatusIndex;
        if(stoneNextStatus == StoneStatusType.Empty)
        {
            return Results.Ok("目前未有手動提子的功能");    
        }

        if (IsAnyoneResign)// 有人在他的回合投子
        {
            // 算地
            return Results.Ok("棋局結束");    
        }
        bool isBlack = stoneNextStatus == StoneStatusType.Black;
        String nowIsNotYourTurn = "目前是另一位棋手的回合，請稍後";
        if(IsMyTurn(isBlack))
        {
            Console.WriteLine(this);
            Console.WriteLine($"{StonesCoords.Count}. {(StoneStatusType) stoneNextStatusIndex}:({x},{y})\n");
            int[] stoneCoordNew = [x, y];
            removeStone(stoneCoordNew, isBlack);// 未完成
            try
            {
                doubleCheckIfItOnlyOneRequest();
            } catch
            {
                
                return Results.Ok(nowIsNotYourTurn);        
            }
            
            StonesCoords.Add(stoneCoordNew);
            IsPlayer1Turn = !IsPlayer1Turn;
            return Results.Ok();
        } else
        {
            return Results.Ok(nowIsNotYourTurn);    
        }
        
    }
}

public class Game{
    
    public int[] playerJoinOrder =[-1,-1];// 紀錄棋手參與狀態
    public int[] wantRecord = [0,1];// 紀錄先後意願
    public int[] grabNums = [0,0];// 抓子給猜
    public bool isReady = false;
    

    public GameRecord record; 

    public Game(GameRecord gameRecord)
    {
        record = gameRecord;
    }

  public override String ToString()
    {
        Func<int[], String> combine =
         (array) => Enumerable.Aggregate<int,String,String>(array,"", (totol, next)=>totol + $",{next}",(s)=>s).TrimEnd();
        Func<List<int[]>, String> combineList =
         (list) => Enumerable.Aggregate<int[],String,String>(list,"", (totol, next)=>totol + $",{combine(next)}",(s)=>s).TrimEnd();
        return $"{base.ToString()}\n" +
        $"\nplayerJoinOrder = {combine(playerJoinOrder)}" +
        $"wantRecord = {combine(wantRecord)}\n" +
        $"grabNums = {grabNums}\n" +
        $"isReady = {isReady}\n";
    }

    private bool isValidWantOrderNum(int wantedOrder) => 0 <= wantedOrder && wantedOrder <= 2;
    
    public void register(int playerID, int wantedOrder, int grabNum){
        Console.WriteLine($"register:playerID = {playerID}, wantedOrder = {wantedOrder}");
        int emptyIndex = Array.IndexOf<int>(playerJoinOrder, -1);
        bool areThere2Players = false;
        if(emptyIndex != -1)
        {
            playerJoinOrder[emptyIndex] = playerID;
            if(isValidWantOrderNum(wantedOrder))
                wantRecord[emptyIndex] = wantedOrder;
            else
            {
                playerJoinOrder[emptyIndex] = -1;
                throw new Exception("Wrong number");
            }
            grabNums[emptyIndex] = grabNum;    
            int theOtherIndex = (emptyIndex + 1) % 2;
            areThere2Players = playerJoinOrder[theOtherIndex] != -1;
        } 
        if(areThere2Players){
            try{
                updateOrder();
            } catch {
                throw new Exception("Failed to Update Order");
            }
            
        }

 
    }

    public bool setOver(bool isPlayer1){          
        if (record.IsMyTurn(isPlayer1))// 我的回合投子，直接結束棋譜紀錄
        {
            record.IsAnyoneResign = true;
            return true; 
        } else
        {
            return false;    
        }
        
    }

    private bool isGuess() => Array.Exists(wantRecord, (n) => n == 2) || wantRecord.First() == wantRecord.Last();

    private void updateOrder()
    {
        if (Array.TrueForAll(wantRecord, (n)=> !isValidWantOrderNum(n)))
        {
            throw new Exception("There is a wrong number!");
        }
        else if(isGuess())
        {
            int firstGrabIndex = Array.IndexOf(wantRecord, 2);
            bool orderSame = firstGrabIndex == -1;
            if(orderSame) firstGrabIndex = 0;// 兩個意願相同直接看抓子，第一個當抓子讓第二個猜
            int theOtherIndex = (firstGrabIndex + 1) % 2;
            int grabNumToGuess = grabNums[firstGrabIndex];
            int guessEvenOrOdd = (wantRecord[theOtherIndex] == 2 || orderSame) ? // 兩個意願相同 或者 兩個都選猜子
                grabNums[theOtherIndex] % 2 // 那就依照第二位抓子是否與第一位抓子同餘來判定是否猜對
                : wantRecord[theOtherIndex];// 不然就是選黑是猜偶數、選白是猜奇數
            bool isGuessCorrect = grabNumToGuess % 2 == guessEvenOrOdd;
            if (isGuessCorrect)
            {
                record.PlayerIdOrder = [playerJoinOrder[theOtherIndex], playerJoinOrder[firstGrabIndex]];
            } else
            {
                record.PlayerIdOrder = [playerJoinOrder[firstGrabIndex], playerJoinOrder[theOtherIndex]];
            }
        } else
        {
            
            for(int i = 0; i < 2; i++)
                record.PlayerIdOrder[wantRecord[i]] = playerJoinOrder[i];
        }
        isReady = true;
        
    }
}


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


class Player
{
    public int id {get;set;}= 0;
    public String name {get;set;}= "";
}


enum CanIUpdateTheStage {
    Player1Turn,
    Player2Turn,
    RefreshPage
}