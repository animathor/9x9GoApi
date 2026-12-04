using Game;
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
Game.Game game = new Game.Game(gameRecord);
// 測試有1人已登記
game.register(playerID: 1, wantedOrder:1, grabNum:15);
// 測試有2人已登記
game.register(playerID: 2, wantedOrder:0, grabNum:100);
Console.WriteLine(gameRecord);
// 測試規則
gameRecord.PlayerIdOrder = [2,1];
gameRecord.IsPlayer1Turn = true;
// 測試提子
// gameRecord.StonesCoords.Add([6,6]);
// gameRecord.StonesCoords.Add([5,6]);
// gameRecord.StonesCoords.Add([5,7]);
// gameRecord.StonesCoords.Add([4,7]);
// gameRecord.StonesCoords.Add([4,6]);
// gameRecord.StonesCoords.Add([6,7]);
// // + 測試提子-邊
// gameRecord.StonesCoords.Add([6,8]);
// gameRecord.removedStoneIndexes.Add(2);
// gameRecord.StonesCoords.Add([5,8]);

// 測試算地
 gameRecord.StonesCoords.Add([6,6]);
 gameRecord.StonesCoords.Add([2,6]);
 gameRecord.StonesCoords.Add([4,7]);
 gameRecord.StonesCoords.Add([2,2]);
 gameRecord.StonesCoords.Add([6,3]);
 gameRecord.StonesCoords.Add([4,1]);
 gameRecord.StonesCoords.Add([6,1]);
 gameRecord.StonesCoords.Add([4,3]);
 gameRecord.StonesCoords.Add([4,5]);
 gameRecord.StonesCoords.Add([3,5]);
 gameRecord.StonesCoords.Add([2,7]);
 gameRecord.StonesCoords.Add([1,7]);
 gameRecord.StonesCoords.Add([3,6]);
 gameRecord.StonesCoords.Add([1,5]);
 gameRecord.StonesCoords.Add([3,4]);
 gameRecord.StonesCoords.Add([2,5]);
 gameRecord.StonesCoords.Add([4,4]);
 gameRecord.StonesCoords.Add([5,3]);
 gameRecord.StonesCoords.Add([2,4]);
 gameRecord.StonesCoords.Add([1,4]);
 gameRecord.StonesCoords.Add([3,3]);
 gameRecord.StonesCoords.Add([2,3]);
 gameRecord.StonesCoords.Add([4,2]);
 gameRecord.StonesCoords.Add([5,2]);
 gameRecord.StonesCoords.Add([3,2]);
 gameRecord.StonesCoords.Add([3,1]);
 gameRecord.StonesCoords.Add([2,1]);
 gameRecord.StonesCoords.Add([1,1]);
 gameRecord.StonesCoords.Add([5,1]);
 gameRecord.StonesCoords.Add([5,4]);
 gameRecord.StonesCoords.Add([5,5]);
 gameRecord.StonesCoords.Add([6,4]);
 gameRecord.StonesCoords.Add([6,5]);
 gameRecord.StonesCoords.Add([6,2]);
 gameRecord.StonesCoords.Add([4,0]);
 gameRecord.StonesCoords.Add([2,0]);
 gameRecord.StonesCoords.Add([5,0]);
 gameRecord.StonesCoords.Add([7,3]);
 gameRecord.StonesCoords.Add([7,1]);
 gameRecord.StonesCoords.Add([7,2]);
 gameRecord.StonesCoords.Add([7,5]);
 gameRecord.StonesCoords.Add([8,1]);
 gameRecord.StonesCoords.Add([7,0]);
 gameRecord.StonesCoords.Add([7,4]);
 gameRecord.StonesCoords.Add([8,0]);
// 測試取得結果
// gameRecord.IsAnyoneResign = true;
// gameRecord.scoring();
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
            GameResult gameResult = gameRecord.scoring();
            Dictionary<String, String> mapResultString = gameResult.getResultStringMap();
            return Results.Json<Dictionary<String, String>>(data:mapResultString, contentType:"application/json charset=utf-8");
        }else{
            return Results.Ok("還未輪到你");
        }

    }else
    {
        return Results.Ok("等待人數湊齊");
    }
}).WithName("PostResign");

// 看結果
app.MapGet("/gameRecord/result", async (HttpRequest request) =>
{
    if (gameRecord.IsAnyoneResign)
    {
        GameResult gameResult = gameRecord.scoring();
        Dictionary<String, String> mapResultString = gameResult.getResultStringMap();
        return Results.Json<Dictionary<String, String>>(data:mapResultString, contentType:"application/json charset=utf-8");
    }else
    {
        return Results.Ok("棋局尚未結束");
    }
}).WithName("GetResult");

app.Run();