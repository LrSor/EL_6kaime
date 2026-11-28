using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Ashikaga.Title
{
    /// <summary>
    /// ボタンにカーソルが乗っている間、対象を少し拡大する。
    /// </summary>
    [RequireComponent(typeof(Selectable))]
    public class ButtonHoverScale : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [Tooltip("拡大する対象。未設定ならこのオブジェクト自身。")]
        [SerializeField] private Transform target;
        [SerializeField] private float hoverScale = 1.1f;
        [Tooltip("拡大・縮小の速さ")]
        [SerializeField] private float speed = 15f;

        private Selectable _selectable;
        private Vector3 _baseScale;
        private bool _pointerOver;

        private void Awake()
        {
            _selectable = GetComponent<Selectable>();
            if (target == null) target = transform;
            _baseScale = target.localScale;
        }

        private void OnDisable()
        {
            _pointerOver = false;
            if (target != null) target.localScale = _baseScale;
        }

        private void Update()
        {
            bool highlighted = _pointerOver && _selectable.IsInteractable();
            Vector3 goal = highlighted ? _baseScale * hoverScale : _baseScale;
            target.localScale = Vector3.Lerp(target.localScale, goal, 1f - Mathf.Exp(-speed * Time.unscaledDeltaTime));
        }

        public void OnPointerEnter(PointerEventData eventData) => _pointerOver = true;
        public void OnPointerExit(PointerEventData eventData) => _pointerOver = false;
    }
}
