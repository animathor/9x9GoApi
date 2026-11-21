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

// 取得棋譜
app.MapGet("/gameRecord", async (bool isPlayer1) => gameRecord.GetUpdate(isPlayer1))
.WithName("GetGameRecord");

// 下子
app.MapPost("/gameRecord/stone", async (bool isPlayer1, int[] stoneCoordNew) =>
   gameRecord.SetStone(isPlayer1, stoneCoordNew))
.WithName("PostGameRecord");

app.Run();

class GameRecord()
{
    public int[] playerIdOrder = [];// 棋手先後
    public bool isPlayer1Turn = true;// 現在是換第一位下嗎?
    public List<int[]> stonesCoords = new List<int[]>(45);// 棋子座標紀錄
    public bool isAnyoneResign = false;// 有人投子了嗎?

    
    public bool IsMyTurn(bool isPlayer1)
    {
        return isPlayer1 == isPlayer1Turn;
    }

    public IResult GetUpdate(bool isPlayer1)
    {
        
        if(IsMyTurn(isPlayer1))
            return Results.Ok(this);
        else
            return Results.Ok();
    }
    public IResult SetStone(bool isPlayer1, int[] stoneCoordNew)
    {
        if(IsMyTurn(isPlayer1))
        {
            isPlayer1Turn = !isPlayer1;
            stonesCoords.Add(stoneCoordNew);
            return Results.Ok(this);
        } else
        {
            return Results.Ok();
        }
     
    }    
}
