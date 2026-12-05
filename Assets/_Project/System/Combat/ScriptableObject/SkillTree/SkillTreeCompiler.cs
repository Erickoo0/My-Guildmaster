using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// Resolves the player's SkillTreeLedger and compiles a SkillTree into a fresh SkillDataInstance
/// using deterministic phase ordering: Behavior modifiers first, then Set -> Add -> Multiply.
/// </summary>
public static class SkillTreeCompiler
{

	/// <summary>
	/// Pairs a modifier with its compilation phase priority and blueprint order index for stable sorting.
	/// </summary>
	private readonly struct ScheduledModifier
	{
		public readonly ModifierSkillBase Modifier;
		public readonly int Priority;
		public readonly int OrderIndex;

		public ScheduledModifier(ModifierSkillBase modifier, int priority, int orderIndex)
		{
			Modifier = modifier;
			Priority = priority;
			OrderIndex = orderIndex;
		}
	}
	#region PUBLIC_API

	/// <summary>
	/// Compiles the given SkillTree using the player's matching SkillTreeLedger.
	/// </summary>
	public static SkillDataInstance CompileSkillDataInstance(SkillTree skillTree)
	{
		if (skillTree == null || skillTree.SkillData == null)
		{
			Debug.LogWarning("[SkillTreeCompiler] Cannot compile because SkillTree or its bound SkillData is null.");
			return null;
		}

		SkillTreeLedger skillTreeLedger = SkillTreeLedgerController.Instance?.GetSkillTreeLedger(skillTree.SkillData.ID);
		return CompileSkillDataInstance(skillTree, skillTreeLedger);
	}

	/// <summary>
	/// Gets or creates the player's SkillTreeLedger for the given SkillTree.
	/// </summary>
	public static SkillTreeLedger GetOrCreateSkillTreeLedger(SkillTree skillTree)
	{
		if (skillTree == null || skillTree.SkillData == null)
		{
			Debug.LogWarning("[SkillTreeCompiler] Cannot create SkillTreeLedger because SkillTree or its bound SkillData is null.");
			return null;
		}

		return SkillTreeLedgerController.Instance?.GetOrCreateSkillTreeLedger(skillTree.SkillData.ID);
	}

	#endregion

	#region COMPILATION_PIPELINE

	private static SkillDataInstance CompileSkillDataInstance(SkillTree skillTree, SkillTreeLedger skillTreeLedger)
	{
		// 1. Clone a fresh runtime SkillDataInstance from the base blueprint
		SkillDataInstance compiledInstance = skillTree.SkillData.CreateSkillDataInstance();
		if (compiledInstance == null)
		{
			Debug.LogWarning($"[SkillTreeCompiler] '{skillTree.SkillData.name}' failed to create a SkillDataInstance.");
			return null;
		}

		// 2. Apply all allocated node modifiers in deterministic phase order
		ApplyAllocatedSkillNodes(skillTree, skillTreeLedger, compiledInstance);
		return compiledInstance;
	}

	private static void ApplyAllocatedSkillNodes(SkillTree skillTree, SkillTreeLedger skillTreeLedger, SkillDataInstance compiledInstance)
	{
		if (skillTreeLedger?.Allocations == null || skillTree.SkillNodes == null) return;

		// 1. Warn about any stale allocation IDs that no longer exist in the SkillTree asset
		WarnMissingAllocatedNodes(skillTree, skillTreeLedger);

		// 2. Gather all active modifiers in deterministic SkillTree blueprint order
		List<ScheduledModifier> scheduledModifiers = CollectScheduledModifiers(skillTree, skillTreeLedger);

		// 3. Sort stably by compilation phase (Behaviors -> Set -> Add -> Multiply) then blueprint order
		scheduledModifiers.Sort((a, b) =>
		{
			int priorityComparison = a.Priority.CompareTo(b.Priority);
			return priorityComparison != 0 ? priorityComparison : a.OrderIndex.CompareTo(b.OrderIndex);
		});

		// 4. Execute each modifier in deterministic order
		foreach (ScheduledModifier entry in scheduledModifiers)
			entry.Modifier.ApplyModifier(compiledInstance);
	}

	private static void WarnMissingAllocatedNodes(SkillTree skillTree, SkillTreeLedger skillTreeLedger)
	{
		foreach (SkillNodeAllocation allocation in skillTreeLedger.Allocations)
		{
			if (allocation == null || allocation.AllocatedSkillPoints <= 0) continue;

			if (!skillTree.ContainsNode(allocation.SkillNodeID))
				Debug.LogWarning($"[SkillTreeCompiler] Ledger for '{skillTreeLedger.SkillDataID}' references missing node '{allocation.SkillNodeID}'.", skillTree);
		}
	}

	private static List<ScheduledModifier> CollectScheduledModifiers(SkillTree skillTree, SkillTreeLedger skillTreeLedger)
	{
		List<ScheduledModifier> scheduledModifiers = new List<ScheduledModifier>();
		int orderIndex = 0;

		foreach (SkillNode skillNode in skillTree.SkillNodes)
		{
			if (skillNode == null || skillNode.Modifiers == null) continue;

			int pointsAllocated = skillTreeLedger.GetAllocatedSkillPoints(skillNode.ID);
			if (pointsAllocated <= 0) continue;

			for (int point = 0; point < pointsAllocated; point++)
			{
				foreach (ModifierSkillBase modifier in skillNode.Modifiers)
				{
					if (modifier == null) continue;
					scheduledModifiers.Add(new ScheduledModifier(modifier, modifier.CompilationPriority, orderIndex++));
				}
			}
		}

		return scheduledModifiers;
	}

	#endregion
}
