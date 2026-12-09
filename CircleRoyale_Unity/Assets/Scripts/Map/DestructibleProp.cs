using UnityEngine;

namespace CircleRoyale
{
    public class DestructibleProp : MonoBehaviour
    {
        public float maxHealth = 120f;
        public float currentHealth = 120f;
        public bool blocksLineOfSight = true;

        private SpriteRenderer _sr;
        private Color _baseColor;

        public void Init(float hp, SpriteRenderer sr, bool blocksLos = true)
        {
            maxHealth = hp;
            currentHealth = hp;
            _sr = sr;
            if (_sr != null) _baseColor = _sr.color;
            blocksLineOfSight = blocksLos;
        }

        public void TakeDamage(float dmg)
        {
            currentHealth -= dmg;
            if (_sr != null)
            {
                float ratio = Mathf.Clamp01(currentHealth / maxHealth);
                _sr.color = Color.Lerp(new Color(0.35f, 0.2f, 0.2f), _baseColor, 0.35f + 0.65f * ratio);
            }
            if (currentHealth <= 0f)
            {
                Destroy(gameObject);
            }
        }
    }

    public class TreeCanopyFade : MonoBehaviour
    {
        private SpriteRenderer _canopyRenderer;
        private Color _normalColor;
        private Transform _localPlayer;

        public void Init(SpriteRenderer canopy)
        {
            _canopyRenderer = canopy;
            _normalColor = canopy.color;
        }

        private void Update()
        {
            if (_canopyRenderer == null) return;
            if (_localPlayer == null && GameManager.Instance != null && GameManager.Instance.LocalPlayer != null)
                _localPlayer = GameManager.Instance.LocalPlayer.transform;

            if (_localPlayer != null)
            {
                float d = Vector2.Distance(_localPlayer.position, transform.position);
                float targetAlpha = d < 2.6f ? 0.32f : 1.0f;
                Color c = _canopyRenderer.color;
                c.a = Mathf.MoveTowards(c.a, targetAlpha, Time.deltaTime * 5f);
                _canopyRenderer.color = c;
            }
        }
    }
}
