using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// Data asset defining a reusable cutscene as an ordered list of polymorphic <see cref="CutsceneStep"/> actions.
/// </summary>
[CreateAssetMenu(fileName = "Cutscene_New", menuName = "Cutscene/Cutscene Sequence", order = 0)]
public class CutsceneSequenceSo : ScriptableObject
{
	[Header("Identity")]
	[SerializeField] private string _cutsceneName;

	[Header("Playback Options")]
	[SerializeField] private bool _hideHud = true;
	[SerializeField] private bool _pauseWorldTime = true;

	[Header("Completion")]
	[Tooltip("Optional GameFlag set when cutscene finishes.")]
	[SerializeField] private GameFlagSo _completionFlag;
	[SerializeField] private bool _completionFlagSetState = true;

	[Header("Steps")]
	[SerializeReference, SubclassSelector]
	private List<CutsceneStep> _cutsceneStepsList = new List<CutsceneStep>();

	public string CutsceneName => !string.IsNullOrWhiteSpace(_cutsceneName) ? _cutsceneName : name;
	public bool HideHud => _hideHud;
	public bool PauseWorldTime => _pauseWorldTime;
	public GameFlagSo CompletionFlag => _completionFlag;
	public bool CompletionFlagSetState => _completionFlagSetState;
	public IReadOnlyList<CutsceneStep> CutsceneStepsList => _cutsceneStepsList;
}
