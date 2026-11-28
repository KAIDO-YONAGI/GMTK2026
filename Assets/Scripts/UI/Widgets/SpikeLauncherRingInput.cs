using Gameplay.Spikes;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace UI.Widgets
{
    public class SpikeLauncherRingInput : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField] private SpikeLauncher spikeLauncher;

        [Header("勾选后禁用旋转")]
        public bool disableRotation;
        public Color disabledColor = Color.gray;

        private bool isDragging;
        private Vector2 lastPointerPosition;
        private Graphic _graphic;
        private Color _originalColor;

        private void Awake()
        {
            CacheGraphic();
            Debug.Assert(spikeLauncher != null, nameof(spikeLauncher), this);
            ApplyState();
        }

        private void OnValidate()
        {
            CacheGraphic();
            ApplyState();
        }

        private void CacheGraphic()
        {
            if (_graphic != null) return;
            _graphic = GetComponent<Graphic>();
            if (_graphic != null)
                _originalColor = _graphic.color;
        }

        private void ApplyState()
        {
            // 本组件可能挂在没有 Graphic 的节点上（OnValidate 编辑期也会走这里），图形查找失败时只跳过染色。
            if (_graphic == null) return;
            _graphic.color = disableRotation ? disabledColor : _originalColor;
        }

        public void Set()
        {
            disableRotation = true;
            ApplyState();
        }

        public void Unset()
        {
            disableRotation = false;
            ApplyState();
        }

        public void Revert()
        {
            disableRotation = !disableRotation;
            ApplyState();
        }

        private Camera GetCamera()
        {
            return Camera.main;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            isDragging = true;
            lastPointerPosition = eventData.position;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!isDragging) return;
            if (disableRotation) return;

            Vector2 currentPointerPosition = eventData.position;
            Vector2 centerScreenPosition = RectTransformUtility.WorldToScreenPoint(
                GetCamera(), spikeLauncher.transform.position);

            Vector2 previousDirection = lastPointerPosition - centerScreenPosition;
            Vector2 currentDirection = currentPointerPosition - centerScreenPosition;

            if (previousDirection.sqrMagnitude < 0.001f || currentDirection.sqrMagnitude < 0.001f)
            {
                lastPointerPosition = currentPointerPosition;
                return;
            }

            float angleDelta = Vector2.SignedAngle(previousDirection, currentDirection);
            spikeLauncher.RotateByMouse(angleDelta);

            lastPointerPosition = currentPointerPosition;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            isDragging = false;
        }

        private void OnDisable()
        {
            isDragging = false;
        }
    }
}
