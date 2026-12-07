using DG.Tweening;
using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// Adds a calm, staggered scale-and-fade overshoot entrance animation across spawned UI elements.
/// </summary>
public class UIFeedbackSpawnStaggered : MonoBehaviour
{
	[Header("Entrance Settings")]
	[SerializeField, Range(0f, 1f)] private float _startScale = 0.85f;
	[SerializeField, Min(0.01f)] private float _duration = 0.25f;
	[SerializeField, Min(0f)] private float _staggerDelay = 0.05f;
	[Tooltip("Caps total stagger time so long lists don't take too long")]
	[SerializeField, Min(0f)] private float _staggerDelayCap = 0.35f;
	[SerializeField, Min(0f)] private float _overshoot = 1.4f;

	[Header("Fade Settings")]
	[SerializeField] private bool _fadeCanvasGroup = true;

	#region HELPERS

	private void AnimateSingleTarget(RectTransform target, float delay)
	{
		// 1. Cancel any active tweens on target and set to starting scale
		target.DOKill();
		target.localScale = Vector3.one*_startScale;

		// 2. Ease smoothly to full scale with a soft overshoot, snapping to full scale if disabled mid-animation
		target
			.DOScale(Vector3.one, _duration)
			.SetDelay(delay)
			.SetEase(Ease.OutBack, _overshoot)
			.SetUpdate(true)
			.SetLink(target.gameObject, LinkBehaviour.CompleteAndKillOnDisable);

		// 3. Optionally fade in a CanvasGroup if one is attached to the target
		if (!_fadeCanvasGroup)
			return;

		CanvasGroup canvasGroup = target.GetComponent<CanvasGroup>();
		if (canvasGroup == null)
			return;

		canvasGroup.DOKill();
		canvasGroup.alpha = 0f;

		canvasGroup
			.DOFade(1f, _duration*0.75f)
			.SetDelay(delay)
			.SetEase(Ease.OutQuad)
			.SetUpdate(true)
			.SetLink(canvasGroup.gameObject, LinkBehaviour.CompleteAndKillOnDisable);
	}

	#endregion

	#region PUBLIC_API

	/// <summary>
	/// Animates an explicit list of slots.
	/// </summary>
	public void PlayEntrance(IReadOnlyList<RectTransform> targets)
	{
		if (targets == null || targets.Count == 0)
			return;

		// 1. Iterate through the list of targets and stagger each entrance
		for (int i = 0; i < targets.Count; i++)
		{
			RectTransform target = targets[i];
			if (target == null || !target.gameObject.activeInHierarchy)
				continue;

			float delay = Mathf.Min(i*_staggerDelay, _staggerDelayCap);
			AnimateSingleTarget(target, delay);
		}
	}

	/// <summary>
	/// Animates all active direct children of a container.
	/// </summary>
	public void PlayEntranceFromContainer(Transform container)
	{
		if (container == null)
			return;

		int visibleIndex = 0;

		for (int i = 0; i < container.childCount; i++)
		{
			Transform child = container.GetChild(i);
			if (child == null || !child.gameObject.activeInHierarchy)
				continue;

			if (child is RectTransform rectTarget)
			{
				float delay = Mathf.Min(visibleIndex*_staggerDelay, _staggerDelayCap);
				AnimateSingleTarget(rectTarget, delay);
				visibleIndex++;
			}
		}
	}

	#endregion
}
