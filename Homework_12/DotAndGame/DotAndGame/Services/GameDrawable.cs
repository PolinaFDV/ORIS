namespace DotAndGame.Services;

public class GamePoint
{
    public double X { get; set; }
    public double Y { get; set; }
    public string PlayerId { get; set; } = "";
}

public class GameDrawable : IDrawable
{
    public List<GamePoint> Points { get; set; } = new();

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        canvas.FillColor = Colors.White;
        canvas.FillRectangle(dirtyRect);

        canvas.StrokeColor = Colors.Gray;
        canvas.StrokeSize = 1;
        canvas.DrawRectangle(dirtyRect);

        foreach (var p in Points)
        {
            float x = (float)(p.X * dirtyRect.Width);
            float y = (float)(p.Y * dirtyRect.Height);

            canvas.FillColor = Colors.Red;
            canvas.FillCircle(x, y, 10);
        }
    }
}