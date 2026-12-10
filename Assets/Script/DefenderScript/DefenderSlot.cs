using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class DefenderSlot : MonoBehaviour
{
    public Sprite DefenderSprite;
    public GameObject DefenderObject;
    public Image icon;
    public TextMeshProUGUI labelText;

    private void OnValidate()
    {
        if (icon == null) return;

        if(DefenderSprite)
        {
            icon.enabled = true;
            icon.sprite = DefenderSprite;
        } else
        {
            icon.enabled = false;
        }
    }
}
