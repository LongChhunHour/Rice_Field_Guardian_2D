using UnityEngine;

public class GameManager : MonoBehaviour
{
    public GameObject draggingObject;
    public GameObject currentContainer;
    public static GameManager instance;

    private void Awake()
    {
        instance = this;
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    /// <summary>
    /// Places the defender being dragged into the empty container under it.
    /// Returns true if it was placed.
    /// </summary>
    public bool PlaceObject()
    {
        if (draggingObject == null) return false;

        ObjectDragging dragging = draggingObject.GetComponent<ObjectDragging>();
        if (dragging == null || dragging.card == null || dragging.card.object_game == null) return false;

        // Find the container under the dragged object
        Collider2D hit = Physics2D.OverlapPoint(
            draggingObject.transform.position,
            LayerMask.GetMask("Container")
        );
        if (hit == null) return false;

        ObjectContainer container = hit.GetComponent<ObjectContainer>();
        if (container == null || container.isFull) return false;

        Instantiate(
            dragging.card.object_game,
            container.transform.position,
            Quaternion.identity,
            container.transform
        );

        container.SetFull();
        currentContainer = null;
        return true;
    }
}
