using System.Numerics;
using Raylib_cs;

public class Renderer
{
	public void Init(int width, int height, string title)
	{
		Raylib.InitWindow(width, height, title);
		Raylib.SetTargetFPS(60);
	}

	public void Close()
	{
		Raylib.CloseWindow();
	}

	public bool ShouldClose()
	{
		Raylib.WindowShouldClose();
		return Raylib.WindowShouldClose();
	}

	public void BeginFrame()
	{
		Raylib.BeginDrawing();
		Raylib.ClearBackground(Color.RayWhite);
	}

	public void EndFrame()
	{
		Raylib.EndDrawing();
	}

	public void DrawUI()
	{
		Raylib.DrawText("Controls: W/S (Throttle), A/D (Steering), R (Reset Car)", 20, 20, 20, Color.DarkGray);
		Raylib.DrawText("Track Editor: Left Click (Add Wall), Right Click (Cancel Chain)", 20, 50, 20, Color.DarkGray);
	}

	public void DrawTrack(Track track)
	{
		foreach (var wall in track.Walls)
		{
			Vector2 startPx = wall.Start * GameConfig.PixelsPerMeter;
			Vector2 endPx = wall.End * GameConfig.PixelsPerMeter;

			Raylib.DrawLineV(startPx, endPx, Color.Black);
		}
	}

	public void DrawDrawingPreview(Vector2 startPoint)
	{
		Raylib.DrawLineV(startPoint, Raylib.GetMousePosition(), Color.Green);
	}

	public void DrawCar(Car car)
	{
		float ppm = GameConfig.PixelsPerMeter;
		Vector2 screenPosition = car.Position * ppm;
		float orientationDeg = car.Orientation * (180.0f / (float)Math.PI);

		float bodyLengthPx = 4.2f * ppm;
		float bodyWidthPx = 1.8f * ppm;
		Vector2 bodyOrigin = new Vector2(bodyLengthPx * 0.5f, bodyWidthPx * 0.5f);

		Raylib.DrawRectanglePro(
			new Rectangle(screenPosition.X, screenPosition.Y, bodyLengthPx, bodyWidthPx),
			bodyOrigin,
			orientationDeg,
			(car.IsFrontSliding && car.IsRearSliding ? Color.Red : Color.Lime)
		);

		float wheelLengthPx = 0.65f * ppm;
		float wheelWidthPx = 0.28f * ppm;
		Vector2 wheelOrigin = new Vector2(wheelLengthPx * 0.5f, wheelWidthPx * 0.5f);

		float frontAxleX = 1.25f;   // DistanceCOMToFrontAxle
		float rearAxleX = -1.25f;   // -DistanceCOMToRearAxle
		float trackHalfY = 0.85f;

		Vector2[] wheelLocalOffsets =
		{
			new Vector2(frontAxleX, -trackHalfY), // Front-Left
			new Vector2(frontAxleX,  trackHalfY), // Front-Right
			new Vector2(rearAxleX,  -trackHalfY), // Rear-Left
			new Vector2(rearAxleX,   trackHalfY), // Rear-Right
		};

		float cosO = (float)Math.Cos(car.Orientation);
		float sinO = (float)Math.Sin(car.Orientation);
		float steerDeg = car.CurrentSteeringAngle * (180.0f / (float)Math.PI);

		Vector2 orientationVector = new Vector2(
			cosO * 20.0f,
			sinO * 20.0f
		);

		for (int i = 0; i < wheelLocalOffsets.Length; i++)
		{
			bool isFrontWheel = i < 2;
			Vector2 local = wheelLocalOffsets[i];

			// Rotate local axle offset by car orientation into world space, then scale to pixels
			Vector2 worldOffset = new Vector2(
				(local.X * cosO) - (local.Y * sinO),
				(local.X * sinO) + (local.Y * cosO)
			);
			Vector2 wheelScreenPos = screenPosition + (worldOffset * ppm);

			// Only front wheels steer; rear wheels stay aligned with car body
			float wheelAngleDeg = isFrontWheel ? (orientationDeg + steerDeg) : orientationDeg;
			Color wheelColor = isFrontWheel
				? (car.IsFrontSliding ? Color.Red : Color.Black)
				: (car.IsRearSliding ? Color.Red : Color.Black);

			Raylib.DrawRectanglePro(
				new Rectangle(wheelScreenPos.X, wheelScreenPos.Y, wheelLengthPx, wheelWidthPx),
				wheelOrigin,
				wheelAngleDeg,
				wheelColor
			);
		}

		// debug

		Raylib.DrawLineV(screenPosition, screenPosition+ orientationVector, Color.Blue);
		Raylib.DrawText(car.DebugData, 20, 80, 20, Color.DarkGray);
	}

	public static Vector2 GetMousePosition() => Raylib.GetMousePosition();
	public static bool IsMouseButtonPressed(MouseButton button) => Raylib.IsMouseButtonPressed(button);
}