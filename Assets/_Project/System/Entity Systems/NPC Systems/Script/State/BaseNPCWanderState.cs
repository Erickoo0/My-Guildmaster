using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// Base movement state for NPCs navigating between Points of Interest (POIs).
/// Handles POI selection, cross-location transit routing via LocationRouter, anti-stuck recovery, and POI arrival/teleporting.
/// </summary>
public abstract class BaseNPCWanderState : State<NPCController>
{

	protected readonly float _positionCheckInterval = 0.5f;
	protected readonly float _stuckThreshold = 0.1f;
	protected readonly float _stuckTimerMax = 5f;
	protected int _currentPOIIndex = 0;
	protected bool _isMovingToTransit = false;
	protected Vector2 _lastPosition;
	protected List<PointOfInterest> _poiList = new List<PointOfInterest>();
	protected float _positionCheckTimer;
	protected PointOfInterest _selectedPOI;
	protected float _stuckTimer;
	[Header("Pathing Logic")]
	public string stateName;
	[SerializeField] protected bool walkInSequence = false;

	#region STATE_LIFECYCLE

	/// <summary>
	/// Resets navigation state, resolves target POIs, and begins pathfinding toward the first destination.
	/// </summary>
	public override void Enter()
	{
		// 1. Reset state flags and cached destination
		_selectedPOI = null;
		_isMovingToTransit = false;
		_stuckTimer = 0f;
		_positionCheckTimer = _positionCheckInterval;
		_lastPosition = controller.transform.position;

		// 2. Resolve target POI IDs through the global POIRegistry
		_poiList = POIRegistry.GetPOIByIDs(GetPOITargetIDs());

		// 3. Enable pathfinding and pick a destination if valid POIs exist; otherwise stay idle in place
		if (_poiList.Count > 0)
		{
			if (controller.aiLerp != null)
			{
				controller.aiLerp.canSearch = true;
				controller.aiLerp.canMove = true;
			}

			SetNewDestination();
		} else
		{
			if (controller.aiLerp != null)
			{
				controller.aiLerp.canSearch = false;
				controller.aiLerp.canMove = false;
			}

			controller.EntityAnimator?.SetMoveAnimation(Vector2.zero);
		}
	}

	/// <summary>
	/// Drives movement animations, checks for destination arrival, and monitors for stuck movement.
	/// </summary>
	public override void Update()
	{
		if (controller.aiLerp == null) return;

		// 1. Pause wander updates while knocked back or without an active destination
		if (controller.EntityMover != null && controller.EntityMover.IsKnockedBack) return;
		if (_selectedPOI == null) return;

		// 2. Trigger arrival handling once A* pathfinding finishes reaching the target
		if (!controller.aiLerp.pathPending && controller.aiLerp.reachedEndOfPath)
		{
			OnReachedDestination();
			return;
		}

		// 3. Drive movement animations and monitor for stuck movement
		controller.EntityAnimator?.SetMoveAnimation(controller.aiLerp.velocity);
		CheckForStuck();
	}

	/// <summary>
	/// Stops pathfinding, resets movement animation to idle, and records this state as the previous state.
	/// </summary>
	public override void Exit()
	{
		// 1. Stop pathfinding and anchor destination to current Position
		if (controller.aiLerp != null)
		{
			controller.aiLerp.canSearch = false;
			controller.aiLerp.destination = controller.transform.position;
		}

		// 2. Clear residual movement input and return animator to idle
		controller.EntityMover?.SetMoveDirection(Vector2.zero);
		controller.EntityAnimator?.SetMoveAnimation(Vector2.zero);

		// 3. Record this state as the previous state
		stateMachine.SetPreviousState(this);
	}

	#endregion

	#region PATHFINDING_AND_ARRIVAL

	/// <summary>
	/// Returns the list of POI IDs this wander state should target. Overridden by concrete schedule/override states.
	/// </summary>
	protected virtual List<string> GetPOITargetIDs() => new List<string>();

	/// <summary>
	/// Selects the next target POI, routes through a transit doorway if in a different <see cref="GameLocationSo"/>,
	/// and dispatches the destination to A* pathfinding.
	/// </summary>
	protected virtual void SetNewDestination()
	{
		if (_poiList == null || _poiList.Count == 0) return;

		// 1. Pick the ultimate destination sequentially or randomly
		PointOfInterest ultimateDestination;
		if (walkInSequence)
		{
			if (_currentPOIIndex >= _poiList.Count) _currentPOIIndex = 0;
			ultimateDestination = _poiList[_currentPOIIndex];
			_currentPOIIndex++;
		} else
		{
			ultimateDestination = _poiList[Random.Range(0, _poiList.Count)];
		}

		// 2. Route through the next transit node if the destination is in another location
		if (controller.currentLocation != null && ultimateDestination.Location != null && controller.currentLocation != ultimateDestination.Location)
		{
			PointOfInterest transitNode = LocationRouter.GetNextTransitNode(controller.currentLocation, ultimateDestination.Location);
			if (transitNode != null)
			{
				_isMovingToTransit = true;
				_selectedPOI = transitNode;
			} else
			{
				Debug.LogError($"[{controller.gameObject.name}] is stuck! No route from {controller.currentLocation} to {ultimateDestination.Location}");
				return;
			}
		} else
		{
			// Already in the destination location; walk directly to the target POI
			_isMovingToTransit = false;
			_selectedPOI = ultimateDestination;
		}

		// 3. Send the resolved destination to A* pathfinding
		controller.aiLerp.destination = _selectedPOI.transform.position;
		controller.aiLerp.SearchPath();
	}

	/// <summary>
	/// Handles teleporting (for doorway POIs) or updating location and facing direction (for normal POIs).
	/// Shared between standard wander states and override wander states.
	/// </summary>
	protected void ProcessPOIArrival()
	{
		if (_selectedPOI == null) return;

		// 1. If the arrived POI is a teleporter, warp to its linked destination POI
		if (!string.IsNullOrEmpty(_selectedPOI.TeleportPOI))
		{
			PointOfInterest teleportTarget = POIRegistry.GetPOIByID(_selectedPOI.TeleportPOI);
			if (teleportTarget != null)
			{
				controller.aiLerp.Teleport(teleportTarget.transform.position);

				// Clear lingering physics velocity after teleporting
				if (controller._rigidbody2D != null)
					controller._rigidbody2D.linearVelocity = Vector2.zero;

				if (teleportTarget.Location != null)
					controller.currentLocation = teleportTarget.Location;
				controller.EntityAnimator?.FaceDirection(teleportTarget.lookDirection);
			} else
			{
				Debug.LogWarning($"[{controller.gameObject.name}] Teleport failed! Could not find POI with ID: '{_selectedPOI.TeleportPOI}' in the POIRegistry.");
			}
		} else
		{
			// 2. For standard non-teleporter POIs, update location and face the configured direction
			if (_selectedPOI.Location != null)
				controller.currentLocation = _selectedPOI.Location;
			controller.EntityAnimator?.FaceDirection(_selectedPOI.lookDirection);
		}
	}

	/// <summary>
	/// Processes arrival at the active POI, skips idle when crossing transit doors, and enters IdleState.
	/// </summary>
	protected virtual void OnReachedDestination()
	{
		if (_selectedPOI == null) return;

		// 1. Execute teleport or standard arrival facing/location update
		ProcessPOIArrival();

		// 2. Skip the idle wait if we only reached an intermediate transit doorway
		if (_isMovingToTransit)
		{
			_isMovingToTransit = false;

			if (controller.IdleState is NPCIdleState idleState)
				idleState.SkipNextIdle();
		}

		// 3. Transition to IdleState before selecting the next wander target
		stateMachine.ChangeState(controller.IdleState);
	}

	private void CheckForStuck()
	{
		// 1. Wait until the next Position-sampling interval
		_positionCheckTimer -= Time.deltaTime;
		if (_positionCheckTimer > 0f) return;

		// 2. Accumulate stuck time when movement over the interval is below threshold
		if (Vector2.Distance(_lastPosition, controller.transform.position) < _stuckThreshold)
			_stuckTimer += _positionCheckInterval;
		else
			_stuckTimer = 0f;

		// 3. Re-roll a destination if stuck longer than the allowed threshold
		if (_stuckTimer > _stuckTimerMax)
		{
			Debug.Log($"[{controller.gameObject.name}] stuck! Resetting path.");
			_stuckTimer = 0f;
			SetNewDestination();
		}

		// 4. Reset sampling window for the next check
		_lastPosition = controller.transform.position;
		_positionCheckTimer = _positionCheckInterval;
	}

	#endregion
}
