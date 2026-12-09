using UnityEngine;

namespace CircleRoyale
{
    public class Projectile : MonoBehaviour
    {
        private CharacterEntity _owner;
        private Vector2 _direction;
        private float _speed;
        private float _damage;
        private float _maxRange;
        private float _traveled;
        private float _knockback;
        private float _structureMult;

        // Explosive / Grenade properties
        private bool _isExplosive;
        private bool _isThrownGrenade;
        private float _fuseTimer;
        private float _explosionRadius;
        private float _selfDamageFactor;
        private GrenadeEffectType _effectType;

        private Rigidbody2D _rb;

        public static void SpawnBullet(CharacterEntity owner, Vector2 pos, Vector2 dir, float speed, float damage, float range, float knockback, float structureMult, Color color)
        {
            GameObject go = new GameObject("Bullet");
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralAssetFactory.SquareSprite;
            sr.color = color;
            sr.sortingOrder = 15;
            go.transform.localScale = new Vector3(0.45f, 0.11f, 1f);

            var col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.16f;

            var p = go.AddComponent<Projectile>();
            p._owner = owner;
            p._direction = dir.normalized;
            p._speed = speed;
            p._damage = damage;
            p._maxRange = range;
            p._knockback = knockback;
            p._structureMult = structureMult;
        }

        public static void SpawnRocket(CharacterEntity owner, Vector2 pos, Vector2 dir, float speed, float damage, float range, float radius, float knockback, float structureMult, float selfDmg)
        {
            GameObject go = new GameObject("Rocket");
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralAssetFactory.SquareSprite;
            sr.color = new Color(1f, 0.45f, 0.15f);
            sr.sortingOrder = 16;
            go.transform.localScale = new Vector3(0.65f, 0.22f, 1f);

            var col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.25f;

            var p = go.AddComponent<Projectile>();
            p._owner = owner;
            p._direction = dir.normalized;
            p._speed = speed;
            p._damage = damage;
            p._maxRange = range;
            p._isExplosive = true;
            p._explosionRadius = radius;
            p._knockback = knockback;
            p._structureMult = structureMult;
            p._selfDamageFactor = selfDmg;
            p._effectType = GrenadeEffectType.FragExplosion;
        }

        public static void SpawnGrenade(CharacterEntity owner, Vector2 pos, Vector2 dir, float speed, float damage, float fuseTime, float radius, float knockback, float structureMult, float selfDmg, GrenadeEffectType effect)
        {
            GameObject go = new GameObject("Grenade");
            go.transform.position = pos;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralAssetFactory.CircleSprite;
            sr.color = effect == GrenadeEffectType.SmokeCloud ? Color.gray : (effect == GrenadeEffectType.ShockwavePush ? Color.cyan : new Color(0.25f, 0.45f, 0.22f));
            sr.sortingOrder = 16;
            go.transform.localScale = new Vector3(0.35f, 0.35f, 1f);

            var rb = go.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
#if UNITY_6000_0_OR_NEWER
            rb.linearDamping = 2.6f;
            rb.linearVelocity = dir.normalized * speed;
#else
            rb.drag = 2.6f;
            rb.velocity = dir.normalized * speed;
#endif

            var col = go.AddComponent<CircleCollider2D>();
            col.radius = 0.18f;

            var p = go.AddComponent<Projectile>();
            p._rb = rb;
            p._owner = owner;
            p._direction = dir.normalized;
            p._speed = speed;
            p._damage = damage;
            p._isExplosive = true;
            p._isThrownGrenade = true;
            p._fuseTimer = fuseTime;
            p._explosionRadius = radius;
            p._knockback = knockback;
            p._structureMult = structureMult;
            p._selfDamageFactor = selfDmg;
            p._effectType = effect;
        }

        private void Update()
        {
            if (_isThrownGrenade)
            {
                _fuseTimer -= Time.deltaTime;
                if (_fuseTimer <= 0f)
                {
                    Detonate();
                }
                return;
            }

            float step = _speed * Time.deltaTime;
            Vector2 prevPos = transform.position;
            Vector2 nextPos = prevPos + _direction * step;

            // Raycast step to prevent tunneling through thin walls
            RaycastHit2D[] hits = Physics2D.RaycastAll(prevPos, _direction, step + 0.12f);
            foreach (var h in hits)
            {
                if (h.collider == null || h.collider.isTrigger) continue;
                if (_owner != null && h.collider.gameObject == _owner.gameObject) continue;

                HandleImpact(h.collider, h.point);
                return;
            }

            transform.position = nextPos;
            _traveled += step;
            if (_traveled >= _maxRange)
            {
                if (_isExplosive) Detonate();
                else Destroy(gameObject);
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_isThrownGrenade) return;
            if (other.isTrigger) return;
            if (_owner != null && other.gameObject == _owner.gameObject) return;
            HandleImpact(other, transform.position);
        }

        private void HandleImpact(Collider2D other, Vector2 hitPos)
        {
            if (_isExplosive)
            {
                transform.position = hitPos;
                Detonate();
                return;
            }

            var target = other.GetComponent<CharacterEntity>();
            if (target != null && target.IsAlive)
            {
                target.TakeDamage(_damage, _owner, _direction * _knockback, isStormDamage: false);
                Destroy(gameObject);
                return;
            }

            var shield = other.GetComponent<DeployableShield>();
            if (shield != null)
            {
                shield.TakeDamage(_damage * _structureMult);
                Destroy(gameObject);
                return;
            }

            var prop = other.GetComponent<DestructibleProp>();
            if (prop != null)
            {
                prop.TakeDamage(_damage * _structureMult);
                Destroy(gameObject);
                return;
            }

            if (other.CompareTag("Wall") || other.CompareTag("Obstacle"))
            {
                Destroy(gameObject);
            }
        }

        private void Detonate()
        {
            Vector2 center = transform.position;

            if (_effectType == GrenadeEffectType.SmokeCloud)
            {
                SpawnSmokeCloud(center, _explosionRadius);
                Destroy(gameObject);
                return;
            }

            // Visual explosion flash
            SpawnExplosionFlash(center, _explosionRadius, _effectType == GrenadeEffectType.ShockwavePush ? Color.cyan : new Color(1f, 0.55f, 0.15f));
            if (_owner != null && _owner.IsHumanPlayer) _owner.PlayLocalSound("explosion");
            GameManager.Instance?.NotifyGunfire(center, 36f, _owner);

            Collider2D[] hits = Physics2D.OverlapCircleAll(center, _explosionRadius);
            foreach (var h in hits)
            {
                float dist = Vector2.Distance(center, h.transform.position);
                float falloff = Mathf.Clamp01(1f - (dist / Mathf.Max(0.1f, _explosionRadius)) * 0.6f);
                Vector2 pushDir = ((Vector2)h.transform.position - center).normalized;
                if (pushDir.sqrMagnitude < 0.01f) pushDir = Vector2.up;

                var ce = h.GetComponent<CharacterEntity>();
                if (ce != null && ce.IsAlive)
                {
                    float dmg = _damage * falloff;
                    if (ce == _owner) dmg *= _selfDamageFactor;
                    ce.TakeDamage(dmg, _owner, pushDir * (_knockback * falloff), isStormDamage: false);
                }

                var shield = h.GetComponent<DeployableShield>();
                if (shield != null) shield.TakeDamage(_damage * _structureMult * falloff);

                var prop = h.GetComponent<DestructibleProp>();
                if (prop != null) prop.TakeDamage(_damage * _structureMult * falloff);
            }

            Destroy(gameObject);
        }

        private void SpawnExplosionFlash(Vector2 pos, float radius, Color color)
        {
            GameObject flash = new GameObject("ExplosionVFX");
            flash.transform.position = pos;
            var sr = flash.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralAssetFactory.SoftGlowSprite;
            sr.color = color;
            sr.sortingOrder = 25;
            flash.transform.localScale = new Vector3(radius * 2f, radius * 2f, 1f);
            Destroy(flash, 0.25f);
        }

        private void SpawnSmokeCloud(Vector2 pos, float radius)
        {
            GameObject smoke = new GameObject("SmokeCloud");
            smoke.transform.position = pos;
            smoke.tag = "Obstacle"; // Blocks LOS raycasts!
            var sr = smoke.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralAssetFactory.SoftGlowSprite;
            sr.color = new Color(0.75f, 0.78f, 0.82f, 0.88f);
            sr.sortingOrder = 28;
            smoke.transform.localScale = new Vector3(radius * 2.1f, radius * 2.1f, 1f);

            var col = smoke.AddComponent<CircleCollider2D>();
            col.isTrigger = true; // Walkable, but still raycasted for LOS blocking!
            col.radius = 0.42f;

            Destroy(smoke, 9.5f);
        }
    }
}
