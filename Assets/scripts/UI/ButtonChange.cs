using UnityEngine;
using UnityEngine.UI;

public class ButtonChange : MonoBehaviour
{
    [SerializeField] private Image targetImage; // Вложенная картинка-иконка
    [SerializeField] private Sprite firstSprite;
    [SerializeField] private Sprite secondSprite;

    private bool _isSecondActive = false;

    private void Awake()
    {
        // Если поле не задано вручную, берем Image с этого же объекта
        if (targetImage == null)
            targetImage = GetComponent<Image>();

        if (targetImage != null && firstSprite != null)
            targetImage.sprite = firstSprite;
    }

    public void ToggleSprite()
    {
        if (targetImage == null) return;

        _isSecondActive = !_isSecondActive;
        targetImage.sprite = _isSecondActive ? secondSprite : firstSprite;
    }
}