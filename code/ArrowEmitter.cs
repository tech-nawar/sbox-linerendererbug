
public class ArrowEmitter : Component
{

	[Property]
	public PrefabFile ArrowPrefab { get; set; }

	/// <summary>
	/// How long the arrow should take to reach the destination.
	/// </summary>
	[Property]
	public float ArrowSpeed { get; set; } = 5f;

	[Property]
	public float ArrowsPerSecond { get; set; } = 3f;

	[Property]
	public float ArrowHeight { get; set; } = 50f;


	public Vector3 ArrowPeak => (Destination!.WorldPosition - Origin!.WorldPosition) * 0.5f + Vector3.Up * ArrowHeight;

	public float PathLength => (Destination!.WorldPosition - Origin!.WorldPosition).Length;

	private TimeUntil TimeUntilNextArrow { get; set; } = 0f;

	[Property]
	public GameObject Origin { get; set; }

	[Property]
	public GameObject Destination { get; set; }

	protected override void OnFixedUpdate()
	{
		base.OnFixedUpdate();

		// Emit arrow from origin to destination
		if ( Origin is null || Destination is null )
		{
			Log.Error( "FreightArrowEmitter: Origin or Destination is not set." );
			return;
		}

		if ( TimeUntilNextArrow <= 0 )
		{
			CreateArrow();
			TimeUntilNextArrow = 1f / ArrowsPerSecond;
		}
	}

	protected void CreateArrow()
	{
		if ( Origin is null || Destination is null )
		{
			Log.Error( "FreightArrowEmitter: Origin or Destination is not set." );
			return;
		}

		var arrowPosition = Origin.WorldPosition;
		var arrowPeak = arrowPosition + (Destination.WorldPosition - Origin.WorldPosition) * 0.5f + Vector3.Up * ArrowHeight;
		var tangent = (arrowPeak - arrowPosition) * 2f;
		if ( tangent == Vector3.Zero )
		{
			tangent = Vector3.Up;
		}
		var arrowRotation = Rotation.LookAt( tangent.Normal, Vector3.Up );

		var arrowObject = GameObject.Clone( ArrowPrefab, new CloneConfig
		{
			Name = $"Arrow",
			Transform = new Transform
			{
				Position = arrowPosition,
				Rotation = arrowRotation
			},
		} );

		arrowObject.SetParent( GameObject );

		var arrow = arrowObject.GetOrAddComponent<Arrow>();
		arrow.Speed = ArrowSpeed;
		arrow.Height = ArrowHeight;
		arrow.Initialize( Destination.WorldPosition );

		arrowObject.Enabled = true;

	}
}

public class Arrow : Component
{

	[Property]
	public float Speed { get; set; } = 5f;

	[Property]
	public float Height { get; set; } = 50f;

	private Vector3 TargetPosition { get; set; } = Vector3.Zero;
	private Vector3 PathPosition { get; set; } = Vector3.Zero;
	private Vector3 VectorToTarget => TargetPosition - PathPosition;
	private Vector3 DirectionToTarget => VectorToTarget.Normal;
	private float DistanceToTargetSquared => VectorToTarget.LengthSquared;
	private float OriginalDistanceToTarget;



	public void Initialize( Vector3 targetPosition )
	{
		PathPosition = WorldPosition;
		TargetPosition = targetPosition;
		OriginalDistanceToTarget = VectorToTarget.Length;
	}

	protected override void OnStart()
	{
		base.OnStart();
	}


	protected override void OnFixedUpdate()
	{
		base.OnFixedUpdate();

		var distanceSquared = DistanceToTargetSquared;

		if ( distanceSquared < 100 )
		{
			GameObject.Destroy();
			return;
		}

		var movementAmount = DirectionToTarget * Speed * Time.Delta;
		if ( distanceSquared < movementAmount.LengthSquared )
		{
			movementAmount = VectorToTarget;
		}

		MoveArrow( movementAmount );
	}

	protected void MoveArrow( Vector3 movementAmount )
	{
		var newPosition = PathPosition + movementAmount;
		PathPosition = newPosition;

		var frac = (OriginalDistanceToTarget - VectorToTarget.Length) / OriginalDistanceToTarget;
		var zOffset = Vector3.Up * (float)(Height * System.MathF.Sin( frac * System.MathF.PI ));

		var actualMovementDelta = newPosition + zOffset - WorldPosition;
		WorldPosition += actualMovementDelta;

		WorldRotation = Rotation.LookAt( actualMovementDelta.Normal );
	}
}
