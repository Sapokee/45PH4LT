using System.Numerics;

public class Car
{
	// units: m, rad, m/s, m/s^2, rad/s, kg, N

	public const float GravitationalPull = 9.81f;

	// state variables
	public Vector2 Position { get; set; }
	public float Orientation { get; set; }
	public float ForwardVelocity { get; set; }
	public float LateralVelocity { get; set; }
	public float AngularVelocity { get; set; }
	public float CurrentSteeringAngle { get; set; }
	public bool IsRearSliding { get; set; } = false;
	public bool IsFrontSliding { get; set; } = false;
	public string DebugData { get; set; } = "";


	// vehicle config
	private const float CenterOfMassHeight = 0.45f;
	private const float DistanceCOMToFrontAxle = 1.25f;
	private const float DistanceCOMToRearAxle = 1.25f;
	private const float wheelBase = DistanceCOMToFrontAxle + DistanceCOMToRearAxle;
	private const float Width = 1.80f;
	private const float Length = 4.20f;

	private const float MaxSteeringAngle = 0.593f;
	private const float SteeringRate = 3.5f;

	private const float MaxAcceleration = 5.5f;
	private const float MaxDeceleration = 10.0f;

	private const float RollingResistance = 0.03f;
	private const float AerodynamicDrag = 0.0025f;

	private const float Mass = 1200f;	
	private const float MomentOfInertia = 2600f;

	// tire and grip
	private const float FullGripSpeed = 1.0f;
	private const float BaseMaxFrontGrip = 10000f;
	private const float BaseMaxRearGrip = 4600f;
	private const float MinimumLoad = 1000f;

	private const float FrontCorneringStiffness = 100000f;
	private const float RearCorneringStiffness = 80000f;

	public void UpdatePhysics(float throttleInput, float brakeInput, float steeringInput, float dt)
	{
		if (dt <= 0f) 
			return;

		// POSITION

		throttleInput = Math.Clamp(throttleInput, 0f, 1.0f);
		brakeInput = Math.Clamp(brakeInput, 0f, 1.0f);

		float acceleration = throttleInput * MaxAcceleration;

		if (brakeInput > 0f)
		{
			if (Math.Abs(ForwardVelocity) > 0.05f)
				acceleration -= Math.Sign(ForwardVelocity) * brakeInput * MaxDeceleration;
			else
				ForwardVelocity = 0f;
		}
		else if (Math.Abs(ForwardVelocity) > 0.05f)
		{
			acceleration -= Math.Sign(ForwardVelocity) * RollingResistance;
		}

		float drag = AerodynamicDrag * ForwardVelocity * MathF.Abs(ForwardVelocity);
		acceleration -= drag;

		//ForwardVelocity += acceleration * dt;

		// WEIGHT TRANSFER

		float totalWeight = Mass * GravitationalPull;
		
		float staticFrontLoad = totalWeight * (DistanceCOMToRearAxle / wheelBase);
		float staticRearLoad = totalWeight * (DistanceCOMToFrontAxle / wheelBase);

		float weightTransfer = (acceleration * Mass * CenterOfMassHeight) / wheelBase;

		float frontLoad = Math.Clamp(staticFrontLoad - weightTransfer, MinimumLoad, float.MaxValue);
		float rearLoad = Math.Clamp(staticRearLoad + weightTransfer, MinimumLoad, float.MaxValue);

		float maxFrontGrip = BaseMaxFrontGrip * (frontLoad / staticFrontLoad);
		float maxRearGrip = BaseMaxRearGrip * (rearLoad / staticRearLoad);

		// AXLE VELOCITIES

		float frontAxleLateral = LateralVelocity + AngularVelocity * DistanceCOMToFrontAxle;
		float cosS = MathF.Cos(CurrentSteeringAngle);
		float sinS = MathF.Sin(CurrentSteeringAngle);

		float frontSlipVelocity = frontAxleLateral * cosS - ForwardVelocity * sinS;
		float rearSlipVelocity = LateralVelocity - (AngularVelocity * DistanceCOMToRearAxle);

		float frontForwardSpeed = ForwardVelocity * cosS + frontAxleLateral * sinS;
		float frontAxleSpeed = MathF.Sqrt(frontForwardSpeed * frontForwardSpeed + frontSlipVelocity * frontSlipVelocity);
		float frontSlipAngle = frontAxleSpeed > 0.01f
			? MathF.Atan2(frontSlipVelocity, MathF.Abs(frontForwardSpeed))
			: 0f;
		float frontSpeedFactor = Math.Clamp(frontAxleSpeed / FullGripSpeed, 0f, 1f);

		float rearForwardSpeed = ForwardVelocity;
		float rearAxleSpeed = MathF.Sqrt(rearForwardSpeed * rearForwardSpeed + rearSlipVelocity * rearSlipVelocity);
		float rearSlipAngle = rearAxleSpeed > 0.01f
			? MathF.Atan2(rearSlipVelocity, MathF.Abs(rearForwardSpeed))
			: 0f;
		float rearSpeedFactor = Math.Clamp(rearAxleSpeed / FullGripSpeed, 0f, 1f);

		float frontForceDemand = -frontSlipAngle * FrontCorneringStiffness;
		float rearForceDemand = -rearSlipAngle * RearCorneringStiffness;

		float frontLateralForce = Math.Clamp(frontForceDemand, -maxFrontGrip, maxFrontGrip) * frontSpeedFactor;
		float rearLateralForce = Math.Clamp(rearForceDemand, -maxRearGrip, maxRearGrip) * rearSpeedFactor;

		// ORIENTATION

		steeringInput = Math.Clamp(steeringInput, -1.0f, 1.0f);

		float targetSteeringAngle = steeringInput * MaxSteeringAngle;

		float steeringDifference = targetSteeringAngle - CurrentSteeringAngle;

		float maxSteeringChange = SteeringRate * dt;

		CurrentSteeringAngle += Math.Clamp(steeringDifference, -maxSteeringChange, maxSteeringChange);

		float sinD = MathF.Sin(CurrentSteeringAngle);
		float cosD = MathF.Cos(CurrentSteeringAngle);

		float forceX = Mass * acceleration - frontLateralForce * sinD;

		ForwardVelocity += (forceX / Mass) * dt;

		// ANGULAR VELOCITY

		float torque = frontLateralForce * cosD * DistanceCOMToFrontAxle
					 - rearLateralForce * DistanceCOMToRearAxle;
		AngularVelocity += (torque / MomentOfInertia) * dt;

		// LATERAL VELOCITY

		float totalLateralForce = frontLateralForce * cosD + rearLateralForce;
		float lateralAcceleration = totalLateralForce / Mass;
		LateralVelocity += lateralAcceleration * dt;

		//LateralVelocity *= 0.98f;

		// WORLD MOVEMENT

		Vector2 forwardDirection = new Vector2(MathF.Cos(Orientation), MathF.Sin(Orientation));
		Vector2 rightDirection = new Vector2(-MathF.Sin(Orientation), MathF.Cos(Orientation));

		Vector2 totalVelocity = (forwardDirection * ForwardVelocity) + (rightDirection * LateralVelocity);
		Position += totalVelocity * dt;

		float angularAcceleration = AngularVelocity * dt;
		Orientation += angularAcceleration;

		float c = MathF.Cos(angularAcceleration), s = MathF.Sin(angularAcceleration);

		ForwardVelocity = ForwardVelocity * c + LateralVelocity * s;
		LateralVelocity = -ForwardVelocity * s + LateralVelocity * c;

		if (throttleInput == 0f && brakeInput == 0f && Math.Abs(ForwardVelocity) < 0.05f)
			ForwardVelocity = 0f;

		// DEBUG

		float speed = MathF.Sqrt((ForwardVelocity * ForwardVelocity) + (LateralVelocity * LateralVelocity));

		const float minSlideSpeed = 0.3f;       // m/s (~14.4 km/h) minimum speed to evaluate sliding
		const float enterSlideAngle = 0.25f;    // rad (~14.3 deg)
		const float exitSlideAngle = 0.15f;     // rad (~8.6 deg) hysteresis

		if (speed < minSlideSpeed)
		{
			IsFrontSliding = false;
			IsRearSliding = false;
		}
		else
		{
			// Front axle hysteresis
			if (IsFrontSliding)
			{
				if (Math.Abs(frontSlipAngle) < exitSlideAngle)
					IsFrontSliding = false;
			}
			else if (MathF.Abs(frontSlipAngle) > enterSlideAngle)
			{
				IsFrontSliding = true;
			}

			// Rear axle hysteresis
			if (IsRearSliding)
			{
				if (Math.Abs(rearSlipAngle) < exitSlideAngle)
					IsRearSliding = false;
			}
			else if (MathF.Abs(rearSlipAngle) > enterSlideAngle)
			{
				IsRearSliding = true;
			}
		}

		DebugData = @"
			Position: " + Position.ToString("n1") +
			"\n" + @"
			LateralVelocity: " + LateralVelocity.ToString("n1") + @"
			ForwardVelocity: " + ForwardVelocity.ToString("n1") + @"
			AngularVelocity: " + AngularVelocity.ToString("n1") + @"
			Orientation: " + Orientation.ToString("n1") + @"
			SteeringInput: " + steeringInput.ToString("n1") + @"
			CurrentSteeringAngle: " + CurrentSteeringAngle.ToString("n1") +
			"\n" + @"
			acceleration: " + acceleration.ToString("n1") +
			"\n" + @"
			frontLoad: " + frontLoad.ToString("n1") + @"
			maxFrontGrip: " + maxFrontGrip.ToString("n1") +
			"\n" + @"
			rearLoad: " + rearLoad.ToString("n1") + @"
			maxRearGrip: " + maxRearGrip.ToString("n1") +
			"\n" + @"
			frontForceDemand: " + frontForceDemand.ToString("n1") + @"
			frontLateralForce: " + frontLateralForce.ToString("n1") + @"
			rearForceDemand: " + rearForceDemand.ToString("n1") + @"
			rearLateralForce: " + rearLateralForce.ToString("n1") +
			"\n" + @"
			torque: " + torque.ToString("n1") + @"
			angularAcceleration: " + angularAcceleration.ToString("n1");
	}
}