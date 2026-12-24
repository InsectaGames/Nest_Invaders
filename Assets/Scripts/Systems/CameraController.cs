using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;

public class CameraController : MonoBehaviour
{
    [Header("Límites")]
    [SerializeField] private Vector2 limiteInferior = new Vector2(-18.5f, -10f);
    [SerializeField] private Vector2 limiteSuperior = new Vector2(18.5f, 10f);

    [Header("Configuración de Velocidad")]
    [SerializeField] private float keyboardSpeed = 6f;
    [SerializeField] private float mouseDragSpeed = 0.02f;

    [Header("Configuración del Zoom 2D")]
    [SerializeField] private float zoomMinimo = 2f;
    [SerializeField] private float zoomMaximo = 7f;
    [SerializeField] private float zoomSpeed = 0.15f;

    [Header("Configuración táctil")]
    [SerializeField] private float touchDragSpeed = 1f;
    [SerializeField] private float touchZoomSpeed = 0.01f;

    private Camera camara;

    private Vector3 lastMousePosition;
    private bool isDragging = false;

    private Vector2 lastTouchPosition;
    private bool isTouchDragging = false;

    private float lastPinchDistance = 0f;

    [Header("Referencias")]
    [SerializeField] private GameFlowController gameFlowController;

    private void Awake()
    {
        camara = GetComponentInChildren<Camera>();

        // Buscar GameFlowController si no está asignado
        if (gameFlowController == null)
            gameFlowController = FindFirstObjectByType<GameFlowController>();

        // Posición inicial según nivel.
        LevelDefinition level = LevelSession.SelectedLevel;

        if (level != null)
        {
            transform.position = new Vector3(level.startingCameraPosition.x, level.startingCameraPosition.y, transform.position.z);

            // Zoom inicial según nivel.
            float startingZoom = level.startingCameraZoom;

            if (camara != null)
                camara.orthographicSize = Mathf.Clamp(startingZoom, zoomMinimo, zoomMaximo);
        }
    }

    private void OnEnable()
    {
        EnhancedTouchSupport.Enable();
    }

    private void OnDisable()
    {
        EnhancedTouchSupport.Disable();
    }

    private void Update()
    {
        if (gameFlowController != null && gameFlowController.GamePaused)
        {
            isDragging = false;
            isTouchDragging = false;
            lastPinchDistance = 0f;
            return;
        }

        HandleKeyboardMovement();
        HandleMouseDrag();
        HandleTouchDrag();
        HandleMouseZoom();
        HandleTouchZoom();

        ApplyCameraLimits();
    }

    // ----------------------------------
    // MOVIMIENTO CON TECLADO
    // ----------------------------------
    private void HandleKeyboardMovement()
    {
        float horizontalInput = 0f;
        float verticalInput = 0f;

        if (Utils.KeyHeld(Key.UpArrow)) verticalInput += 1f;
        if (Utils.KeyHeld(Key.DownArrow)) verticalInput -= 1f;
        if (Utils.KeyHeld(Key.LeftArrow)) horizontalInput -= 1f;
        if (Utils.KeyHeld(Key.RightArrow)) horizontalInput += 1f;

        Vector3 direction = new Vector3(horizontalInput, verticalInput, 0f);

        direction = Vector3.ClampMagnitude(direction, 1f);

        transform.Translate(direction * keyboardSpeed * Time.deltaTime, Space.World);
    }

    // ----------------------------------
    // MOVIMIENTO CON RATON
    // ----------------------------------
    private void HandleMouseDrag()
    {
        if (Touch.activeTouches.Count > 0)
            return;

        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
        {
            isDragging = false;
            return;
        }

        if (!Utils.MouseActive())
            return;

        if (Utils.MouseClicked(Utils.LeftClick))
        {
            isDragging = true;
            lastMousePosition = Utils.GetMousePos();
        }

        if (Utils.MouseReleased(Utils.LeftClick))
        {
            isDragging = false;
        }

        if (!isDragging)
            return;

        Vector2 currentMousePosition = Utils.GetMousePos();
        Vector2 deltaMouse = currentMousePosition - new Vector2(lastMousePosition.x, lastMousePosition.y);

        // Efecto "agarre" (invertir).
        Vector3 mouseDirection = new Vector3(-deltaMouse.x, -deltaMouse.y, 0f);

        transform.Translate(mouseDirection * mouseDragSpeed, Space.World);

        lastMousePosition = currentMousePosition;
    }

    // ----------------------------------
    // MOVIMIENTO TACTIL
    // ----------------------------------

    private void HandleTouchDrag()
    {
        var touches = Touch.activeTouches;

        if (touches.Count == 0)
        {
            isTouchDragging = false;
            return;
        }

        // Dos dedos en pantalla solo para zoom.
        if (touches.Count >= 2)
        {
            isTouchDragging = false;
            return;
        }

        Touch touch = touches[0];

        // Evitar mover la cámara al interactuar con la UI.
        if (touch.phase == UnityEngine.InputSystem.TouchPhase.Began)
        {
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(touch.touchId))
            {
                isTouchDragging = false;
                return;
            }

            lastTouchPosition = touch.screenPosition;
            isTouchDragging = true;
            return;
        }

        if (!isTouchDragging)
            return;

        if (touch.phase == UnityEngine.InputSystem.TouchPhase.Moved)
        {
            Vector2 delta = touch.screenPosition - lastTouchPosition;

            float worldUnitsPerPixel = (camara.orthographicSize * 2f) / Screen.height;

            Vector3 movement = new Vector3(-delta.x, -delta.y, 0f);

            transform.Translate(movement * worldUnitsPerPixel * touchDragSpeed, Space.World);

            lastTouchPosition = touch.screenPosition;
        }

        if (touch.phase == UnityEngine.InputSystem.TouchPhase.Ended || touch.phase == UnityEngine.InputSystem.TouchPhase.Canceled)
            isTouchDragging = false;
    }

    // ----------------------------------
    // ZOOM CON RATON
    // ----------------------------------
    private void HandleMouseZoom()
    {
        if (!Utils.MouseActive() || camara == null || !camara.orthographic || Mouse.current == null)
            return;

        float scroll = Mouse.current.scroll.ReadValue().y;

        if (Mathf.Approximately(scroll, 0f))
            return;

        Vector2 posicionCursor = Utils.GetMousePos();
        float distancia = -camara.transform.position.z / camara.transform.forward.z;
        Vector3 puntoAntes = new Vector3(posicionCursor.x, posicionCursor.y, distancia);
        Vector3 mundoAntes = camara.ScreenToWorldPoint(puntoAntes);

        float newSize = camara.orthographicSize - scroll * zoomSpeed;
        camara.orthographicSize = Mathf.Clamp(newSize, zoomMinimo, zoomMaximo);

        Vector3 mundoDespues = camara.ScreenToWorldPoint(puntoAntes);
        transform.position += mundoAntes - mundoDespues;
    }

    // ----------------------------------
    // ZOOM TACTIL
    // ----------------------------------

    private void HandleTouchZoom()
    {
        if (camara == null || !camara.orthographic)
            return;

        var touches = Touch.activeTouches;

        if (touches.Count < 2)
        {
            lastPinchDistance = 0f;
            return;
        }

        Vector2 touch0 = touches[0].screenPosition;
        Vector2 touch1 = touches[1].screenPosition;

        float currentDistance = Vector2.Distance(touch0, touch1);

        if (lastPinchDistance <= 0f)
        {
            lastPinchDistance = currentDistance;
            return;
        }

        float deltaDistance = currentDistance - lastPinchDistance;
        float newSize = camara.orthographicSize - deltaDistance * touchZoomSpeed;
        camara.orthographicSize = Mathf.Clamp(newSize, zoomMinimo, zoomMaximo);

        lastPinchDistance = currentDistance;
    }

    // ----------------------------------
    // LIMITES DE CAMARA
    // ----------------------------------

    private void ApplyCameraLimits()
    {
        Vector3 position = transform.position;

        float mitadAlto = camara.orthographicSize;
        float mitadAncho = mitadAlto * camara.aspect;

        float minX = limiteInferior.x + mitadAncho;
        float maxX = limiteSuperior.x - mitadAncho;

        float minY = limiteInferior.y + mitadAlto;
        float maxY = limiteSuperior.y - mitadAlto;

        if (minX > maxX)
            position.x = (limiteInferior.x + limiteSuperior.x) / 2f;
        else
            position.x = Mathf.Clamp(position.x, minX, maxX);

        if (minY > maxY)
            position.y = (limiteInferior.y + limiteSuperior.y) / 2f;
        else
            position.y = Mathf.Clamp(position.y, minY, maxY);

        transform.position = position;
    }
}
