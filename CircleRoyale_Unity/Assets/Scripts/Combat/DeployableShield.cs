using UnityEngine;

namespace CircleRoyale
{
    public class DeployableShield : MonoBehaviour
    {
        public float maxHealth = 260f;
        public float currentHealth = 260f;
        private SpriteRenderer _sr;
        private Color _baseColor;

        public void Initialize(float hp, float width, Color tint)
        {
            maxHealth = hp;
            currentHealth = hp;
            gameObject.tag = "Obstacle";

            _sr = gameObject.AddComponent<SpriteRenderer>();
            _sr.sprite = ProceduralAssetFactory.ShieldPlaceableSprite;
            _sr.color = tint;
            _baseColor = tint;
            _sr.sortingOrder = 4;

            transform.localScale = new Vector3(width, 1.8f, 1f);
            var col = gameObject.AddComponent<BoxCollider2D>();
            col.size = new Vector2(1.0f, 0.25f);
        }

        public void TakeDamage(float dmg)
        {
            currentHealth -= dmg;
            if (_sr != null)
            {
                float ratio = Mathf.Clamp01(currentHealth / maxHealth);
                _sr.color = Color.Lerp(new Color(0.8f, 0.2f, 0.2f), _baseColor, ratio);
            }
            if (currentHealth <= 0f)
            {
                Destroy(gameObject);
            }
        }
    }
}
