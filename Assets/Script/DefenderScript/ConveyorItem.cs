using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// A defender card riding the conveyor belt. Press and drag it onto an empty
/// container on the field to place the defender.
/// </summary>
public class ConveyorItem : MonoBehaviour, IDragHandler, IPointerDownHandler, IPointerUpHandler
{
    public float speed = 1f;          // Distance moved left every physics step
    public GameObject object_drag;    // Ghost shown under the pointer while dragging
    public GameObject object_game;    // Defender placed on the field
    public Canvas canvas;

    private GameObject objectDragInstance;
    private GameManager gameManager;
    private bool isDragging;
    private bool reachedEnd;
    private Canvas screenCanvas;

    private void Start()
    {
        gameManager = GameManager.instance;

        if (canvas == null) canvas = GetComponentInParent<Canvas>();
        screenCanvas = VisualUtil.FindScreenCanvas(this);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        // Reached the end of the belt. Don't remove a card the player is holding.
        if (!collision.gameObject.CompareTag("Checkpoint")) return;

        reachedEnd = true;
        if (!isDragging) Destroy(gameObject);
    }

    private void FixedUpdate()
    {
        // Pause the card while it is being dragged so it doesn't slide off the belt.
        if (isDragging) return;

        transform.position -= new Vector3(speed * VisualUtil.UnitScale(screenCanvas), 0, 0);
    }

    // eventData.position works for both mouse and touch (Input.mousePosition does not on mobile).
    public void OnPointerDown(PointerEventData eventData)
    {
        if (object_drag == null || canvas == null || gameManager == null) return;

        isDragging = true;
        objectDragInstance = Instantiate(object_drag, canvas.transform);
        objectDragInstance.transform.position = eventData.position;

        ObjectDragging dragging = objectDragInstance.GetComponent<ObjectDragging>();
        if (dragging != null) dragging.card = this;

        gameManager.draggingObject = objectDragInstance;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (objectDragInstance != null)
        {
            objectDragInstance.transform.position = eventData.position;
        }
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (!isDragging) return;
        isDragging = false;

        bool placed = gameManager != null && gameManager.PlaceObject();

        if (gameManager != null) gameManager.draggingObject = null;
        if (objectDragInstance != null) Destroy(objectDragInstance);

        if (placed || reachedEnd)
        {
            Destroy(gameObject);
        }
    }

    private void OnDestroy()
    {
        // Clean up the ghost if the card is removed mid-drag.
        if (objectDragInstance != null) Destroy(objectDragInstance);
    }
}
