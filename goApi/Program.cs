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
gameRecord.PlayerIdOrder = [1,2];
gameRecord.StonesCoords.Add([4,3]);
gameRecord.StonesCoords.Add([3,4]);
gameRecord.StonesCoords.Add([5,5]);
string jsonString = JsonSerializer.Serialize(gameRecord);
Console.WriteLine(jsonString);

// 取得棋譜
//app.MapGet("/gameRecord", async (bool isPlayer1) => gameRecord.GetUpdate(isPlayer1))
app.MapGet("/gameRecord", async (HttpRequest request) => {
    bool isPlayer1 = await request.ReadFromJsonAsync<bool>();
    return gameRecord.GetUpdate(isPlayer1);
})
.WithName("GetGameRecord");

// 下子
app.MapPost("/gameRecord/stone", async (bool isPlayer1, int[] stoneCoordNew) =>
   gameRecord.SetStone(isPlayer1, stoneCoordNew))
.WithName("PostGameRecord");

app.Run();

class GameRecord()
{
    public int[] PlayerIdOrder { get; set; }  = [];// 棋手先後
    public bool IsPlayer1Turn { get; set; } = true;// 現在是換第一位下嗎?
    public List<int[]> StonesCoords { get; set; } = new List<int[]>(45);// 棋子座標紀錄
    public bool IsAnyoneResign { get; set; } = false;// 有人投子了嗎?

    
    public bool IsMyTurn(bool isPlayer1)
    {
        return isPlayer1 == IsPlayer1Turn;
    }

    public IResult GetUpdate(bool isPlayer1)
    {
        if(IsMyTurn(isPlayer1)){
            // string jsonString = JsonSerializer.Serialize(this);
            JsonSerializerOptions includefields = new JsonSerializerOptions();
            includefields.IncludeFields = true;
            
            return Results.Json(data:this, options:includefields, contentType:"application/json charset=utf-8");
        } else
        {
           return Results.Ok();
        }
            
    }
    public IResult SetStone(bool isPlayer1, int[] stoneCoordNew)
    {
        if(IsMyTurn(isPlayer1))
        {
            IsPlayer1Turn = !isPlayer1;
            StonesCoords.Add(stoneCoordNew);
            string jsonString = JsonSerializer.Serialize(this);
            return Results.Ok(jsonString);
        } else
        {
            return Results.Ok();
        }
     
    }    
}
