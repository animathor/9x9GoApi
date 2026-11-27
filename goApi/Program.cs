using System.Text.Json;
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
gameRecord.PlayerIdOrder = [1,0];
gameRecord.StonesCoords.Add([4,3]);
gameRecord.StonesCoords.Add([3,4]);
gameRecord.StonesCoords.Add([5,5]);
string jsonString = JsonSerializer.Serialize(gameRecord);
Console.WriteLine(jsonString);
Game game = new Game(gameRecord);
// 測試有1人已登記
game.register(playerID: 1, wantedOrder:1, grabNum:15);


// 登記先後意願
app.MapPut("/gameRecord/order", async (HttpRequest request) =>
{
    Dictionary<String, int>? data = await request.ReadFromJsonAsync<Dictionary<String, int>>();
    if(data is Dictionary<String, int>) {
        try
        {
            game.register(data["playerID"],data["wantedOrder"],data["grabNum"]);
        } catch (Exception e){
            return Results.InternalServerError();
        }

        String msg = (game.isReady) ? "準備好了" : "等待人數湊齊";
        return Results.Json<bool>(data:game.isReady, contentType:"application/json charset=utf-8");
    }
    else return Results.BadRequest("No order data");
}).WithName("PutOrder");

// 取得棋譜
//app.MapGet("/gameRecord", async (bool isPlayer1) => gameRecord.GetUpdate(isPlayer1))
app.MapGet("/gameRecord", async (HttpRequest request) => {
    if (game.isReady)
    {
        bool isPlayer1 = await request.ReadFromJsonAsync<bool>();
        return gameRecord.GetUpdate(isPlayer1);    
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
    // public List<int> removedStoneIndexes = new List<int>(45);//對應座標紀錄index的提子
    public bool IsAnyoneResign { get; set; } = false;// 有人投子了嗎?

    
    public bool IsMyTurn(bool isPlayer1)
    {
        return isPlayer1 == IsPlayer1Turn;
    }

    public IResult GetUpdate(bool isPlayer1)
    {
        if(IsMyTurn(isPlayer1)){
            JsonSerializerOptions includefields = new JsonSerializerOptions();
            includefields.IncludeFields = true;
            return Results.Json(data:this, options:includefields, contentType:"application/json charset=utf-8");
        } else
        {
           return Results.Ok();
        }
            
    }

    private void removeStone()
    {
        // 檢查可提之子並記錄進 removedStoneIndexes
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
        if(IsMyTurn(isBlack))
        {
            
            int[] stoneCoordNew = [x, y];
            removeStone();// 未完成
            StonesCoords.Add(stoneCoordNew);
            IsPlayer1Turn = !IsPlayer1Turn;
            return Results.Ok();
        } else
        {
            return Results.Ok("目前是另一位棋手的回合，請稍後，");    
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

    private bool isValidWantOrderNum(int wantedOrder) => 0 <= wantedOrder && wantedOrder <= 2;
    
    public void register(int playerID, int wantedOrder, int grabNum){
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
    // public string[] StoneStatusStrings = new string[3]{"", "黑", "白"};
    public StoneButtonStatus(int x0, int y0, StoneStatusType stoneStatus0, StoneStatusType stoneNextStatus0)
    {
        x = x0;
        y = y0;
        stoneStatus = stoneStatus0;
        stoneNextStatus = stoneNextStatus0;
    }

    // public String getNextStatusString() => StoneStatusStrings[(int) stoneNextStatus];
    // public String getStatusString() => StoneStatusStrings[(int) stoneStatus];
}
