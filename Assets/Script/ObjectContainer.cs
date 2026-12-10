using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A tile on the field that can hold one defender. Highlights while a defender is dragged over it.
/// </summary>
public class ObjectContainer : MonoBehaviour
{
    public bool isFull;
    public Image backgroundImage;   // Highlight shown while hovering
    public GameManager gameManager;

    private void Start()
    {
        if (gameManager == null) gameManager = GameManager.instance;
    }

    public void SetFull()
    {
        isFull = true;
        SetHighlight(false);
    }

    public void OnCollisionEnter2D(Collision2D collision)
    {
        if (isFull || gameManager == null) return;

        if (collision.gameObject.CompareTag("Defender_Object"))
        {
            gameManager.currentContainer = gameObject;
            SetHighlight(true);
        }
    }

    public void OnCollisionExit2D(Collision2D collision)
    {
        if (gameManager == null) return;

        if (collision.gameObject == gameManager.draggingObject)
        {
            if (gameManager.currentContainer == gameObject) gameManager.currentContainer = null;
            SetHighlight(false);
        }
    }

    private void SetHighlight(bool on)
    {
        if (backgroundImage != null) backgroundImage.enabled = on;
    }
}
