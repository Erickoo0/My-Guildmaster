using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

/// <summary>
/// Payload dispatched via <see cref="EventBus.RequestRewardMenu"/> to open <see cref="RewardUI"/>.
/// </summary>
public struct RewardMenuRequest
{
	public string Title;
	public string Subtitle;
	public string ConfirmButtonText;
	public List<RewardDisplayEntry> Entries;
	public Action OnClosed;
}

/// <summary>
/// Stateless service that executes polymorphic <see cref="Reward"/> lists,
/// drops overflow items at the player's feet when inventory is full,
/// and optionally opens the <see cref="RewardUI"/> modal.
/// </summary>
public static class RewardService
{
	private const float OverflowDropRadiusMin = 0.6f;
	private const float OverflowDropRadiusMax = 1.25f;

	#region HELPERS

	private static Vector3 ResolvePlayerPosition()
	{
		GameObject player = GameObject.FindGameObjectWithTag("Player");
		if (player != null)
			return player.transform.position;

		return PlayerStatsManager.Instance != null ? PlayerStatsManager.Instance.transform.position : Vector3.zero;
	}

	#endregion

	#region PUBLIC_API

	public static List<ItemInstance> Grant(
		RewardBundle bundle,
		string fallbackTitle = null,
		Action onModalClosed = null,
		bool deferOverflowDrop = false
	)
	{
		if (bundle == null || !bundle.HasRewards)
		{
			onModalClosed?.Invoke();
			return new List<ItemInstance>();
		}

		string title = !string.IsNullOrWhiteSpace(bundle.RewardMenuTitle)
			? bundle.RewardMenuTitle
			: (!string.IsNullOrWhiteSpace(fallbackTitle) ? fallbackTitle : "Rewards");

		return Grant(
			rewards: bundle.RewardsList,
			showRewardMenu: bundle.ShowRewardMenu,
			modalTitle: title,
			modalSubtitle: null,
			confirmButtonText: "Continue",
			onModalClosed: onModalClosed,
			deferOverflowDrop: deferOverflowDrop);
	}

	/// <summary>
	/// Grants a list of <see cref="Reward"/> objects, returning any inventory-overflow item stacks.
	/// </summary>
	/// <returns></returns>
	public static List<ItemInstance> Grant(
		IReadOnlyList<Reward> rewards,
		bool showRewardMenu = false,
		string modalTitle = "RewardBundle",
		string modalSubtitle = null,
		string confirmButtonText = "Continue",
		Action onModalClosed = null,
		bool deferOverflowDrop = false,
		bool showModalEvenIfEmpty = false
	)
	{
		RewardGrantContext context = new RewardGrantContext
		{
			SuppressUnlockToasts = showRewardMenu,
		};

		List<RewardDisplayEntry> visibleEntries = new List<RewardDisplayEntry>();

		// 1. Collect every reward and collect visible UI entries
		if (rewards != null)
		{
			for (int i = 0; i < rewards.Count; i++)
			{
				Reward reward = rewards[i];
				if (reward == null)
					continue;

				if (reward.TryApply(context, out RewardDisplayEntry entry) && reward.ShowInUI)
					visibleEntries.Add(entry);
			}
		}

		// 2. Drop overflow items at the player's feet immediately unless deferred (respawning)
		if (!deferOverflowDrop && context.OverflowItems.Count > 0)
			DropOverflowItems(context.OverflowItems, ResolvePlayerPosition());

		// 3. Open RewardUI modal when requested or invoke callback immediately
		if (showRewardMenu && (visibleEntries.Count > 0 || showModalEvenIfEmpty))
		{
			EventBus.RequestRewardMenu(new RewardMenuRequest
			{
				Title = modalTitle,
				Subtitle = modalSubtitle,
				ConfirmButtonText = !string.IsNullOrWhiteSpace(confirmButtonText) ? confirmButtonText : "Continue",
				Entries = visibleEntries,
				OnClosed = onModalClosed,
			});
		} else
			onModalClosed?.Invoke();

		return context.OverflowItems;
	}

	/// <summary>
	/// Silently reapplies only load-safe rewards (e.g., unlocked recipes and flags on Research load).
	/// </summary>
	public static void ApplySilentOnLoad(IReadOnlyList<Reward> rewards)
	{
		if (rewards == null || rewards.Count == 0)
			return;

		RewardGrantContext silentContext = new RewardGrantContext
		{
			IsSilentLoad = true,
			SuppressUnlockToasts = true,
		};

		for (int i = 0; i < rewards.Count; i++)
		{
			Reward reward = rewards[i];
			if (reward != null && reward.IsReapplicableOnLoad)
				reward.TryApply(silentContext, out _);
		}
	}

	/// <summary>
	/// Spawns overflow item stacks around <paramref name="originPosition"/> as world <see cref="ItemObject"/> pickups.
	/// </summary>
	public static void DropOverflowItems(IReadOnlyList<ItemInstance> overflowItems, Vector3 originPosition)
	{
		if (overflowItems == null || overflowItems.Count == 0)
			return;

		GameObject defaultPrefab = ItemStoragePlayer.Instance != null
			? ItemStoragePlayer.Instance.DefaultItemObjectPrefab
			: null;

		int droppedStacks = 0;

		for (int i = 0; i < overflowItems.Count; i++)
		{
			ItemInstance overflow = overflowItems[i];
			if (overflow?.DataSo == null || overflow.stackSize <= 0)
				continue;

			GameObject prefab = overflow.DataSo.ItemObject != null ? overflow.DataSo.ItemObject : defaultPrefab;
			if (prefab == null)
				continue;

			Vector2 offset = Random.insideUnitCircle.normalized*Random.Range(OverflowDropRadiusMin, OverflowDropRadiusMax);
			Vector3 dropTarget = originPosition + new Vector3(offset.x, offset.y, 0f);

			GameObject spawned = Object.Instantiate(prefab, originPosition, Quaternion.identity);
			if (spawned.TryGetComponent(out ItemObject itemObject))
				itemObject.SetItemObject(overflow, dropTarget, animate: true);

			droppedStacks++;
		}

		if (droppedStacks > 0)
		{
			EventBus.RequestAnnouncement(AnnouncementRequest.Toast(
				title: "Inventory Full",
				message: "Extra reward items were dropped nearby."));
		}
	}

	#endregion
}
