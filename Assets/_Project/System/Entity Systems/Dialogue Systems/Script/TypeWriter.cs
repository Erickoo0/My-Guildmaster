using System.Collections;
using TMPro;
using UnityEngine;
/// <summary>
/// Reveals TextMeshPro text one character at a time by animating per-character vertex alpha
/// so word-wrapping layout never shifts while typing.
/// </summary>
public class TypeWriter : MonoBehaviour
{
	[Header("Settings")]
	[SerializeField] private float typingSpeed = 0.01f;
	private string _fullText = string.Empty;

	private TMP_Text _textComponent;
	private Coroutine _typingCoroutine;

	public bool IsTyping { get; private set; }

	#region UNITY_LIFECYCLE

	private void Awake() => EnsureTextComponent();

	private void OnDisable()
	{
		// Unity automatically halts coroutines on disable, so clear tracking state to avoid getting stuck
		_typingCoroutine = null;
		IsTyping = false;
	}

	#endregion

	#region PUBLIC_API

	/// <summary>
	/// Replaces the current text and begins revealing it character by character.
	/// </summary>
	public void StartTyping(string body)
	{
		if (!EnsureTextComponent()) return;

		_fullText = body ?? string.Empty;

		if (_typingCoroutine != null)
			StopCoroutine(_typingCoroutine);

		_typingCoroutine = StartCoroutine(TypeText(_fullText));
	}

	/// <summary>
	/// Cancels any active typing coroutine and reveals the entire text immediately.
	/// </summary>
	public void FinishInstantly()
	{
		if (!EnsureTextComponent()) return;

		if (_typingCoroutine != null)
		{
			StopCoroutine(_typingCoroutine);
			_typingCoroutine = null;
		}

		_textComponent.text = _fullText;
		_textComponent.ForceMeshUpdate();
		SetAllCharactersAlpha(255);

		IsTyping = false;
	}

	#endregion

	#region TYPING_IMPLEMENTATION

	private IEnumerator TypeText(string text)
	{
		IsTyping = true;

		// 1. Populate the full text upfront and force TMP to build the final wrapped mesh
		_textComponent.text = text;
		_textComponent.ForceMeshUpdate();

		int totalCharacters = _textComponent.textInfo.characterCount;

		// 2. Hide all characters in a single batched vertex update
		SetAllCharactersAlpha(0);

		// 3. Reveal characters one by one at the configured typing interval
		WaitForSeconds wait = new WaitForSeconds(typingSpeed);
		for (int i = 0; i < totalCharacters; i++)
		{
			if (SetCharacterAlphaVertices(i, 255))
			{
				_textComponent.UpdateVertexData(TMP_VertexDataUpdateFlags.Colors32);
				yield return wait;
			}
		}

		_typingCoroutine = null;
		IsTyping = false;
	}

	private void SetAllCharactersAlpha(byte alpha)
	{
		int totalCharacters = _textComponent.textInfo.characterCount;
		for (int i = 0; i < totalCharacters; i++)
			SetCharacterAlphaVertices(i, alpha);

		// Upload modified vertex colors once for the entire string
		_textComponent.UpdateVertexData(TMP_VertexDataUpdateFlags.Colors32);
	}

	private bool SetCharacterAlphaVertices(int charIndex, byte alpha)
	{
		TMP_TextInfo textInfo = _textComponent.textInfo;
		TMP_CharacterInfo charInfo = textInfo.characterInfo[charIndex];

		// Skip whitespace and control characters that have no visible mesh geometry
		if (!charInfo.isVisible) return false;

		int meshIndex = charInfo.materialReferenceIndex;
		int vertexIndex = charInfo.vertexIndex;
		Color32[] vertexColors = textInfo.meshInfo[meshIndex].colors32;

		vertexColors[vertexIndex + 0].a = alpha;
		vertexColors[vertexIndex + 1].a = alpha;
		vertexColors[vertexIndex + 2].a = alpha;
		vertexColors[vertexIndex + 3].a = alpha;

		return true;
	}

	private bool EnsureTextComponent()
	{
		if (_textComponent == null)
			_textComponent = GetComponent<TMP_Text>();

		return _textComponent != null;
	}

	#endregion
}
