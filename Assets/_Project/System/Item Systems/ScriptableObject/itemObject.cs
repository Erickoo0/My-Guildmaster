using DG.Tweening;
using System;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>
/// World representation of a dropped or held item supporting spawn bounce animations,
/// sprite animation, and player vacuum pickup.
/// </summary>
[RequireComponent(typeof(SpriteRenderer), typeof(BoxCollider2D))]
public class ItemObject : MonoBehaviour
{
	private const string GoldItemID = "Item_Resource_Gold";

	[Header("Settings")]
	[SerializeField] private ItemDataSo startingItemDataSo; // Used only when placing items manually in the Editor

	[Header("Spawn Animation")]
	[SerializeField] private float bounceDuration = 0.5f;
	[SerializeField] private float bounceHeight = 0.65f;
	[SerializeField] private int bounceCount = 3;
	[SerializeField] private float flyDuration = 0.4f;
	[SerializeField] private float jumpPower = 1.2f;

	[Header("Pickup Animation")]
	[SerializeField] private float pullSpeed = 0.2f;
	[SerializeField] private Ease pullEase = Ease.InBack;

	private Sequence _activeSequence;
	private bool _canBePickedUp;
	private Vector3 _defaultScale;
	private ItemInstance _itemInstance;
	private SpriteRenderer _spriteRenderer;

	#region PUBLIC_API

	/// <summary>
	/// Binds an ItemInstance to this world object and optionally plays the drop/bounce spawn animation.
	/// Pass animate = false for held equipment displays so pickup remains disabled.
	/// </summary>
	public void SetItemObject(ItemInstance newItemInstance, Vector3? dropTarget = null, bool animate = true)
	{
		if (newItemInstance == null || newItemInstance.DataSo == null)
		{
			Debug.LogWarning("[ItemObject] Cannot initialize ItemObject with a null ItemInstance or DataSo.", this);
			return;
		}

		// 1. Bind item data, object name, and initial sprite frame
		_itemInstance = newItemInstance;
		gameObject.name = _itemInstance.DataSo.ItemName;

		if (_spriteRenderer != null)
			_spriteRenderer.sprite = _itemInstance.DataSo.PrimaryIcon;

		// 2. Skip spawn animation and keep pickup disabled when used as a non-animated/held visual
		if (!animate)
		{
			_canBePickedUp = false;
			return;
		}

		PlaySpawnAnimation(dropTarget);
	}

	#endregion

	#region UNITY_LIFECYCLE

	private void Awake()
	{
		_spriteRenderer = GetComponent<SpriteRenderer>();
		_defaultScale = transform.localScale;

		if (startingItemDataSo != null)
			SetItemObject(new ItemInstance(startingItemDataSo));
	}

	private void Update()
	{
		if (PauseManager.IsGamePaused)
			return;

		if (_spriteRenderer == null || _itemInstance?.DataSo == null || !_itemInstance.DataSo.IsAnimated)
			return;

		_spriteRenderer.sprite = GlobalHelper.GetAnimatedSprite(_itemInstance.DataSo);
	}

	private void OnTriggerEnter2D(Collider2D collision)
	{
		if (!_canBePickedUp || PauseManager.IsGamePaused)
			return;

		TryPickup(collision);
	}

	private void OnTriggerStay2D(Collider2D collision)
	{
		if (!_canBePickedUp || PauseManager.IsGamePaused)
			return;

		TryPickup(collision);
	}

	private void OnDestroy()
	{
		_activeSequence?.Kill();
		transform.DOKill();
	}

	#endregion

	#region ANIMATION_AND_PICKUP

	private void PlaySpawnAnimation(Vector3? dropTarget)
	{
		_activeSequence?.Kill();
		transform.DOKill();
		_canBePickedUp = false;

		// 1. Generate small random jitter for a lively popcorn drop feel
		float delay = Random.Range(0f, 0.15f);
		float actualJumpPower = jumpPower*Random.Range(0.8f, 1.2f);
		float actualFlyDuration = flyDuration*Random.Range(0.85f, 1.15f);
		float actualBounceHeight = bounceHeight*Random.Range(0.8f, 1.2f);

		// 2. Hide item initially using cached default scale so re-initialization never captures Vector3.zero
		transform.localScale = Vector3.zero;
		_activeSequence = DOTween.Sequence();
		_activeSequence.AppendInterval(delay);
		_activeSequence.Append(transform.DOScale(_defaultScale, 0.2f).SetEase(Ease.OutBack));

		// 3. Arc toward dropTarget when provided by a container or drop source
		Vector3 finalPosition = dropTarget ?? transform.position;
		if (dropTarget.HasValue)
		{
			_activeSequence.Join(transform.DOJump(finalPosition, actualJumpPower, 1, actualFlyDuration).SetEase(Ease.Linear));
			_activeSequence.AppendCallback(() => _canBePickedUp = true);
		}

		// 4. Append decaying bounces using exponential falloff so high bounceCounts never turn negative
		int safeBounceCount = Mathf.Max(0, bounceCount);
		for (int i = 0; i < safeBounceCount; i++)
		{
			float currentBounceHeight = actualBounceHeight*Mathf.Pow(0.6f, i);
			float currentDuration = Mathf.Max(0.05f, bounceDuration*Mathf.Pow(0.8f, i));

			_activeSequence.Append(transform.DOMoveY(finalPosition.y + currentBounceHeight, currentDuration*0.5f).SetEase(Ease.OutQuad));
			_activeSequence.Append(transform.DOMoveY(finalPosition.y, currentDuration*0.5f).SetEase(Ease.InQuad));
		}

		// 5. Clear sequence reference and enable pickup when finished
		_activeSequence.OnComplete(() =>
		{
			_activeSequence = null;
			_canBePickedUp = true;
		});
	}

	private async void TryPickup(Collider2D collision)
	{
		if (collision == null || !collision.CompareTag("Player") || _itemInstance?.DataSo == null)
			return;

		Vector3 originalPosition = transform.position;
		bool isGold = _itemInstance.DataSo.ItemID == GoldItemID;

		// 1. Lock out re-triggering and stop any active spawn tween
		_canBePickedUp = false;
		_activeSequence?.Kill();
		_activeSequence = null;
		transform.DOKill();

		try
		{
			// 2. Vacuum-pull and shrink toward the player
			transform.DOScale(Vector3.zero, pullSpeed).SetEase(Ease.InBack);
			await transform.DOMove(collision.transform.position, pullSpeed).SetEase(pullEase).AsyncWaitForCompletion();

			// Guard against scene unload or destruction mid-animation
			if (this == null || gameObject == null)
				return;

			// 3. Deliver gold or inventory items to the player
			if (isGold)
			{
				if (GoldManager.Instance != null)
				{
					// Play sfx
					if (AudioManager.Instance != null)
						AudioManager.Instance.PlaySfx(AudioManager.Instance.DefaultGoldPickupSfx);

					GoldManager.Instance.AddGold(_itemInstance.stackSize);
					Destroy(gameObject);
					return;
				}
			} else if (ItemStoragePlayer.Instance != null && ItemStoragePlayer.Instance.AddItems(_itemInstance))
			{
				// Play Sfx
				if (AudioManager.Instance != null)
					AudioManager.Instance.PlaySfx(AudioManager.Instance.DefaultItemPickupSfx);

				Destroy(gameObject);
				return;
			}

			// 4. Restore visibility and Position if pickup failed (e.g., inventory full)
			RestoreFailedPickup(originalPosition);
		} catch (Exception e)
		{
			Debug.LogError($"[ItemObject] Failed to pick up '{name}': {e.Message}");

			if (this != null && gameObject != null)
				RestoreFailedPickup(originalPosition);
		}
	}

	private void RestoreFailedPickup(Vector3 restorePosition)
	{
		transform.DOKill();
		_activeSequence?.Kill();

		// Pop back to the original ground spot and pause briefly before allowing another pickup attempt
		_activeSequence = DOTween.Sequence();
		_activeSequence.Append(transform.DOMove(restorePosition, 0.2f).SetEase(Ease.OutQuad));
		_activeSequence.Join(transform.DOScale(_defaultScale, 0.2f).SetEase(Ease.OutBack));
		_activeSequence.AppendInterval(0.6f);
		_activeSequence.OnComplete(() =>
		{
			_activeSequence = null;
			_canBePickedUp = true;
		});
	}

	#endregion
}
