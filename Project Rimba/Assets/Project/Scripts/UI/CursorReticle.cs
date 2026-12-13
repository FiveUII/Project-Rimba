using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using ProjectRimba.Player;
using ProjectRimba.Systems;

namespace ProjectRimba.UI
{
    [RequireComponent(typeof(Image))]
    public class CursorReticle : MonoBehaviour
    {
        [SerializeField] private OrangutanController playerController;
        [SerializeField] private Color normalColor = Color.white;
        [SerializeField] private Color grabbableColor = new Color(0.3f, 1f, 0.45f, 1f);
        [SerializeField] private Color grabbingColor = new Color(1f, 0.85f, 0.2f, 1f);

        private Image _image;
        private RectTransform _rectTransform;
        private bool _lastShowSystemCursor = true;

        private void Awake()
        {
            _image = GetComponent<Image>();
            _rectTransform = GetComponent<RectTransform>();
            _image.raycastTarget = false;
        }

        private void OnEnable()
        {
            ApplyCursorState(force: true);
        }

        private void OnDisable()
        {
            Cursor.visible = true;
            _lastShowSystemCursor = true;
        }

        private void OnDestroy()
        {
            Cursor.visible = true;
        }

        private void ApplyCursorState(bool force = false)
        {
            bool showSystemCursor = Time.timeScale <= 0.001f || StageFlowManager.IsPaused || TutorialZone.IsModalBlockingInput;
            if (force || showSystemCursor != _lastShowSystemCursor)
            {
                Cursor.visible = showSystemCursor;
                _lastShowSystemCursor = showSystemCursor;
            }
            if (_image != null)
            {
                _image.enabled = !showSystemCursor;
            }
        }

        private void Update()
        {
            ApplyCursorState();

            if (!_image.enabled) return;

            if (Mouse.current != null)
            {
                _rectTransform.position = Mouse.current.position.ReadValue();
            }

            if (playerController == null) return;

            if (playerController.IsGrappling)
            {
                _image.color = grabbingColor;
            }
            else
            {
                _image.color = playerController.IsNearGrabbable ? grabbableColor : normalColor;
            }
        }
    }
}
