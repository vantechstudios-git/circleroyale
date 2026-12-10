using System.Collections.Generic;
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

        // Creative Special Effects
        private WeaponSpecialEffect _specialEffect;
        private float _specialPower;
        private int _bouncesLeft;
        private int _piercesLeft;
        private bool _isFlameStream;
        private float _initialSpeed;
        private HashSet<GameObject> _hitTargets;

        // Explosive / Grenade properties
        private bool _isExplosive;
        private static readonly RaycastHit2D[] _hitBuffer = new RaycastHit2D[16];
        private static ContactFilter2D _solidFilter;
        private static bool _filterInit;

        private bool _isThrownGrenade;
        private float _fuseTimer;
        private float _explosionRadius;
        private float _selfDamageFactor;
        private GrenadeEffectType _effectType;

        private Rigidbody2D _rb;
        private SpriteRenderer _sr;
        private Color _baseColor;

        private static Material _trailMat;

        private static Material GetTrailMaterial()
        {
            if (_trailMat != null) return _trailMat;
            Shader sh = Shader.Find("Sprites/Default")
                ?? Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default")
                ?? Shader.Find("UI/Default");
            _trailMat = new Material(sh);
            return _trailMat;
        }

        public static void SpawnBullet(
            CharacterEntity owner, Vector2 pos, Vector2 dir, float speed, float damage, float range,
            float knockback, float structureMult, Color color, float lengthScale = 1.0f, float widthScale = 1.0f,
            WeaponSpecialEffect special = WeaponSpecialEffect.None, float specialPower = 1f, int pierceCount = 0)
        {
            bool isFlame = special == WeaponSpecialEffect.FlameStream;

            GameObject go = new GameObject(isFlame ? "FlamePuff" : "Bullet");
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);

            var sr = go.AddComponent<SpriteRenderer>();
            if (isFlame)
            {
                sr.sprite = ProceduralAssetFactory.SoftGlowSprite;
                sr.color = new Color(color.r, color.g, color.b, 0.92f);
                sr.sortingOrder = 16;
                go.transform.localScale = new Vector3(0.65f, 0.65f, 1f);
            }
            else
            {
                sr.sprite = ProceduralAssetFactory.BulletSprite;
                sr.color = color;
                sr.sortingOrder = 15;
                go.transform.localScale = new Vector3(0.72f * lengthScale, 0.55f * widthScale, 1f);

                var trail = go.AddComponent<TrailRenderer>();
                trail.material = GetTrailMaterial();
                trail.time = special == WeaponSpecialEffect.PiercingLaser ? 0.22f : (speed > 60f ? 0.13f : 0.085f);
                trail.startWidth = 0.14f * widthScale;
                trail.endWidth = 0.01f;
                trail.minVertexDistance = 0.08f;
                trail.sortingOrder = 14;
                Gradient grad = new Gradient();
                grad.SetKeys(
                    new[] { new GradientColorKey(Color.Lerp(color, Color.white, 0.45f), 0f), new GradientColorKey(color, 1f) },
                    new[] { new GradientAlphaKey(0.92f, 0f), new GradientAlphaKey(0f, 1f) }
                );
                trail.colorGradient = grad;
            }

            var col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = isFlame ? 0.42f : 0.16f;

            var p = go.AddComponent<Projectile>();
            p._sr = sr;
            p._baseColor = color;
            p._owner = owner;
            p._direction = dir.normalized;
            p._speed = speed;
            p._initialSpeed = speed;
            p._damage = damage;
            p._maxRange = range;
            p._knockback = knockback;
            p._structureMult = structureMult;
            p._specialEffect = special;
            p._specialPower = specialPower;
            p._isFlameStream = isFlame;
            p._bouncesLeft = special == WeaponSpecialEffect.Ricochet ? Mathf.Max(1, Mathf.RoundToInt(specialPower)) : 0;
            p._piercesLeft = isFlame ? 3 : (special == WeaponSpecialEffect.PiercingLaser ? Mathf.Max(1, pierceCount) : 0);
            if (p._piercesLeft > 0) p._hitTargets = new HashSet<GameObject>();
        }

        public static void SpawnRocket(
            CharacterEntity owner, Vector2 pos, Vector2 dir, float speed, float damage, float range,
            float radius, float knockback, float structureMult, float selfDmg,
            WeaponSpecialEffect special = WeaponSpecialEffect.None, float specialPower = 1f, Color accent = default)
        {
            GameObject go = new GameObject("Rocket");
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);

            Color trailHead = accent.a > 0.1f ? accent : new Color(1f, 0.65f, 0.18f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralAssetFactory.RocketSprite;
            sr.color = accent.a > 0.1f ? Color.Lerp(Color.white, accent, 0.55f) : Color.white;
            sr.sortingOrder = 16;
            bool isSwarm = special == WeaponSpecialEffect.Homing;
            go.transform.localScale = isSwarm ? new Vector3(0.68f, 0.68f, 1f) : new Vector3(0.95f, 0.95f, 1f);

            var trail = go.AddComponent<TrailRenderer>();
            trail.material = GetTrailMaterial();
            trail.time = isSwarm ? 0.18f : 0.24f;
            trail.startWidth = isSwarm ? 0.15f : 0.24f;
            trail.endWidth = 0.04f;
            trail.minVertexDistance = 0.1f;
            trail.sortingOrder = 15;
            Gradient grad = new Gradient();
            grad.SetKeys(
                new[]
                {
                    new GradientColorKey(trailHead, 0f),
                    new GradientColorKey(new Color(0.75f, 0.72f, 0.70f), 0.35f),
                    new GradientColorKey(new Color(0.45f, 0.45f, 0.48f), 1f)
                },
                new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0.45f, 0.5f), new GradientAlphaKey(0f, 1f) }
            );
            trail.colorGradient = grad;

            var col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = isSwarm ? 0.18f : 0.25f;

            var p = go.AddComponent<Projectile>();
            p._sr = sr;
            p._baseColor = sr.color;
            p._owner = owner;
            p._direction = dir.normalized;
            p._speed = speed;
            p._initialSpeed = speed;
            p._damage = damage;
            p._maxRange = range;
            p._isExplosive = true;
            p._explosionRadius = radius;
            p._knockback = knockback;
            p._structureMult = structureMult;
            p._selfDamageFactor = selfDmg;
            p._effectType = GrenadeEffectType.FragExplosion;
            p._specialEffect = special;
            p._specialPower = specialPower;
        }

        public static void SpawnGrenade(
            CharacterEntity owner, Vector2 pos, Vector2 dir, float speed, float damage, float fuseTime,
            float radius, float knockback, float structureMult, float selfDmg, GrenadeEffectType effect,
            WeaponSpecialEffect special = WeaponSpecialEffect.None, float specialPower = 1f)
        {
            GameObject go = new GameObject("Grenade");
            go.transform.position = pos;

            Color tint = effect switch
            {
                GrenadeEffectType.SmokeCloud => new Color(0.62f, 0.66f, 0.70f),
                GrenadeEffectType.ShockwavePush => new Color(0.28f, 0.80f, 1f),
                GrenadeEffectType.MolotovFire => new Color(1.00f, 0.44f, 0.12f),
                _ => special == WeaponSpecialEffect.ClusterBomb ? new Color(0.88f, 0.28f, 0.24f) : new Color(0.32f, 0.56f, 0.26f)
            };

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralAssetFactory.GrenadeSprite;
            sr.color = tint;
            sr.sortingOrder = 16;
            go.transform.localScale = new Vector3(0.45f, 0.45f, 1f);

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
            p._sr = sr;
            p._baseColor = tint;
            p._owner = owner;
            p._direction = dir.normalized;
            p._speed = speed;
            p._initialSpeed = speed;
            p._damage = damage;
            p._isExplosive = true;
            p._isThrownGrenade = true;
            p._fuseTimer = fuseTime;
            p._explosionRadius = radius;
            p._knockback = knockback;
            p._structureMult = structureMult;
            p._selfDamageFactor = selfDmg;
            p._effectType = effect;
            p._specialEffect = special;
            p._specialPower = specialPower;
        }

        private void Update()
        {
            if (_isThrownGrenade)
            {
                _fuseTimer -= Time.deltaTime;
                if (_rb != null)
                {
#if UNITY_6000_0_OR_NEWER
                    float spd = _rb.linearVelocity.magnitude;
#else
                    float spd = _rb.velocity.magnitude;
#endif
                    transform.Rotate(0f, 0f, spd * 35f * Time.deltaTime);
                }

                if (_sr != null && _fuseTimer < 0.6f)
                {
                    bool blink = Mathf.FloorToInt(_fuseTimer * 16f) % 2 == 0;
                    _sr.color = blink ? new Color(1f, 0.28f, 0.22f) : _baseColor;
                }

                if (_fuseTimer <= 0f) Detonate();
                return;
            }

            // Flame stream expands & cools along flight
            if (_isFlameStream)
            {
                float progress = Mathf.Clamp01(_traveled / Mathf.Max(0.5f, _maxRange));
                _speed = Mathf.Lerp(_initialSpeed, _initialSpeed * 0.42f, progress);
                float scale = Mathf.Lerp(0.65f, 2.05f, progress);
                transform.localScale = new Vector3(scale, scale, 1f);
                if (_sr != null)
                {
                    Color fc = Color.Lerp(_baseColor, new Color(0.92f, 0.22f, 0.05f), progress);
                    fc.a = Mathf.Lerp(0.90f, 0.12f, progress * progress);
                    _sr.color = fc;
                }
            }

            // Homing smart-bullet / swarm-rocket gentle steering
            if (_specialEffect == WeaponSpecialEffect.Homing)
            {
                ApplyHomingSteering();
            }

            float step = _speed * Time.deltaTime;
            Vector2 prevPos = transform.position;
            Vector2 nextPos = prevPos + _direction * step;

            if (!_filterInit)
            {
                _solidFilter = new ContactFilter2D();
                _solidFilter.NoFilter();
                _solidFilter.useTriggers = false;
                _filterInit = true;
            }

            int hitCount = Physics2D.Raycast(prevPos, _direction, _solidFilter, _hitBuffer, step + 0.14f);
            RaycastHit2D closestHit = default;
            float bestDist = float.MaxValue;
            for (int i = 0; i < hitCount; i++)
            {
                var h = _hitBuffer[i];
                if (h.collider == null || h.collider.isTrigger) continue;
                if (_owner != null && h.collider.gameObject == _owner.gameObject) continue;
                if (_hitTargets != null && _hitTargets.Contains(h.collider.gameObject)) continue;
                var hitEntity = h.collider.GetComponent<CharacterEntity>();
                if (hitEntity != null && _owner != null && _owner.IsSameTeam(hitEntity)) continue;
                if (h.distance < bestDist)
                {
                    bestDist = h.distance;
                    closestHit = h;
                }
            }

            if (closestHit.collider != null)
            {
                HandleImpact(closestHit.collider, closestHit.point, closestHit.normal);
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

        private void ApplyHomingSteering()
        {
            float searchRange = _isExplosive ? 13f : 9f;
            float turnRate = _isExplosive ? 3.8f : 4.6f;
            Collider2D[] cols = Physics2D.OverlapCircleAll(transform.position, searchRange);
            CharacterEntity best = null;
            float bestScore = 999f;
            for (int i = 0; i < cols.Length; i++)
            {
                var ce = cols[i].GetComponent<CharacterEntity>();
                if (ce == null || !ce.IsAlive || ce == _owner) continue;
                Vector2 toTarget = ((Vector2)ce.transform.position - (Vector2)transform.position).normalized;
                float dot = Vector2.Dot(_direction, toTarget);
                if (dot < 0.35f) continue; // Only steer inside forward cone
                float dist = Vector2.Distance(transform.position, ce.transform.position);
                if (dist < bestScore)
                {
                    bestScore = dist;
                    best = ce;
                }
            }

            if (best != null)
            {
                Vector2 desired = ((Vector2)best.transform.position - (Vector2)transform.position).normalized;
                _direction = Vector2.Lerp(_direction, desired, Time.deltaTime * turnRate).normalized;
                transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(_direction.y, _direction.x) * Mathf.Rad2Deg);
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_isThrownGrenade) return;
            if (other.isTrigger) return;
            if (_owner != null && other.gameObject == _owner.gameObject) return;
            if (_hitTargets != null && _hitTargets.Contains(other.gameObject)) return;
            Vector2 approxNormal = ((Vector2)transform.position - (Vector2)other.ClosestPoint(transform.position)).normalized;
            HandleImpact(other, transform.position, approxNormal);
        }

        private void HandleImpact(Collider2D other, Vector2 hitPos, Vector2 hitNormal)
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
                ApplySpecialOnCharacterHit(target, hitPos);

                if (_piercesLeft > 0 && _hitTargets != null)
                {
                    _piercesLeft--;
                    _hitTargets.Add(other.gameObject);
                    _damage *= 0.85f;
                    return;
                }

                Destroy(gameObject);
                return;
            }

            var shield = other.GetComponent<DeployableShield>();
            if (shield != null)
            {
                shield.TakeDamage(_damage * _structureMult);
                SpawnImpactSparks(hitPos, -_direction, new Color(0.35f, 0.85f, 1f), 4);
                if (TryRicochet(hitPos, hitNormal)) return;
                Destroy(gameObject);
                return;
            }

            var prop = other.GetComponent<DestructibleProp>();
            if (prop != null)
            {
                prop.TakeDamage(_damage * _structureMult);
                SpawnImpactSparks(hitPos, -_direction, _isFlameStream ? new Color(1f, 0.42f, 0.1f) : new Color(1f, 0.80f, 0.35f), 4);
                if (TryRicochet(hitPos, hitNormal)) return;
                Destroy(gameObject);
                return;
            }

            if (other.CompareTag("Wall") || other.CompareTag("Obstacle"))
            {
                SpawnImpactSparks(hitPos, -_direction, _baseColor, 4);
                if (TryRicochet(hitPos, hitNormal)) return;
                Destroy(gameObject);
            }
        }

        private bool TryRicochet(Vector2 hitPos, Vector2 hitNormal)
        {
            if (_bouncesLeft <= 0 || hitNormal.sqrMagnitude < 0.01f) return false;
            _bouncesLeft--;
            _direction = Vector2.Reflect(_direction, hitNormal.normalized).normalized;
            transform.position = hitPos + _direction * 0.12f;
            transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(_direction.y, _direction.x) * Mathf.Rad2Deg);
            _damage *= 1.08f; // Slight bankshot bonus!
            SpawnImpactSparks(hitPos, hitNormal, new Color(1f, 0.92f, 0.35f), 5);
            return true;
        }

        private void ApplySpecialOnCharacterHit(CharacterEntity target, Vector2 hitPos)
        {
            switch (_specialEffect)
            {
                case WeaponSpecialEffect.Burn:
                case WeaponSpecialEffect.FlameStream:
                    float dps = _specialEffect == WeaponSpecialEffect.FlameStream ? Mathf.Max(6f, _specialPower) : Mathf.Max(5f, _specialPower);
                    target.ApplyBurn(dps, 3.0f, _owner);
                    SpawnImpactSparks(hitPos, -_direction, new Color(1f, 0.45f, 0.08f), 4);
                    break;

                case WeaponSpecialEffect.FrostSlow:
                    target.ApplyFrostSlow(Mathf.Clamp(_specialPower, 0.20f, 0.55f), 1.8f);
                    SpawnImpactSparks(hitPos, -_direction, new Color(0.45f, 0.92f, 1f), 5);
                    break;

                case WeaponSpecialEffect.Lifesteal:
                    if (_owner != null && _owner.IsAlive)
                        _owner.HealFromLifesteal(_damage * Mathf.Clamp(_specialPower, 0.12f, 0.50f));
                    SpawnImpactSparks(hitPos, -_direction, new Color(0.95f, 0.16f, 0.32f), 4);
                    break;

                case WeaponSpecialEffect.ChainLightning:
                    TriggerChainLightning(target, hitPos);
                    break;
            }
        }

        private void TriggerChainLightning(CharacterEntity primaryTarget, Vector2 hitPos)
        {
            float jumpRadius = 6.5f;
            Collider2D[] nearby = Physics2D.OverlapCircleAll(hitPos, jumpRadius);
            int jumpsLeft = Mathf.Clamp(Mathf.RoundToInt(_specialPower), 1, 3);
            for (int i = 0; i < nearby.Length && jumpsLeft > 0; i++)
            {
                var sec = nearby[i].GetComponent<CharacterEntity>();
                if (sec == null || !sec.IsAlive || sec == _owner || sec == primaryTarget) continue;

                sec.TakeDamage(_damage * 0.55f, _owner, Vector2.zero, isStormDamage: false);
                SpawnLightningArc(hitPos, sec.transform.position, new Color(0.42f, 0.88f, 1f));
                jumpsLeft--;
            }
        }

        public static void SpawnLightningArc(Vector2 from, Vector2 to, Color color)
        {
            GameObject go = new GameObject("LightningArc");
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.material = GetTrailMaterial();
            lr.startWidth = 0.12f;
            lr.endWidth = 0.08f;
            lr.startColor = Color.white;
            lr.endColor = color;
            lr.sortingOrder = 26;

            const int pts = 7;
            lr.positionCount = pts;
            Vector2 delta = to - from;
            Vector2 perp = new Vector2(-delta.y, delta.x).normalized;
            for (int i = 0; i < pts; i++)
            {
                float t = i / (float)(pts - 1);
                Vector2 p = Vector2.Lerp(from, to, t);
                if (i > 0 && i < pts - 1)
                    p += perp * Random.Range(-0.45f, 0.45f);
                lr.SetPosition(i, new Vector3(p.x, p.y, 0f));
            }
            Destroy(go, 0.12f);
        }

        public static void SpawnImpactSparks(Vector2 pos, Vector2 normalDir, Color color, int count)
        {
            Vector2 baseDir = normalDir.sqrMagnitude > 0.01f ? normalDir.normalized : Vector2.up;
            for (int i = 0; i < count; i++)
            {
                GameObject sp = new GameObject("ImpactSpark");
                sp.transform.position = pos;
                float angleJitter = Random.Range(-65f, 65f);
                Vector2 velDir = (Quaternion.Euler(0, 0, angleJitter) * baseDir).normalized;
                sp.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(velDir.y, velDir.x) * Mathf.Rad2Deg);
                float len = Random.Range(0.35f, 0.65f);
                sp.transform.localScale = new Vector3(len, 0.32f, 1f);

                var sr = sp.AddComponent<SpriteRenderer>();
                sr.sprite = ProceduralAssetFactory.SparkSprite;
                sr.color = color;
                sr.sortingOrder = 24;

                var fx = sp.AddComponent<QuickParticle>();
                fx.velocity = velDir * Random.Range(4.5f, 9.5f);
                fx.lifetime = Random.Range(0.11f, 0.19f);
                fx.drag = 10f;
            }
        }

        private void Detonate()
        {
            Vector2 center = transform.position;

            if (_effectType == GrenadeEffectType.SmokeCloud)
            {
                SpawnSmokeCloud(center, _explosionRadius);
                SoundLibrary.PlaySpatial("throw_grenade", center, 24f, 0.5f, 0.08f);
                Destroy(gameObject);
                return;
            }

            if (_effectType == GrenadeEffectType.MolotovFire)
            {
                SpawnFirePatch(center, _explosionRadius, _owner, Mathf.Max(12f, _specialPower));
                SpawnImpactSparks(center, Vector2.up, new Color(1f, 0.45f, 0.1f), 12);
                SoundLibrary.PlaySpatial("shoot_flame", center, 34f, 0.72f, 0.06f);
                GameManager.Instance?.NotifyGunfire(center, 26f, _owner);
                Destroy(gameObject);
                return;
            }

            // Visual explosion flash + sparks
            Color flashCol = _effectType == GrenadeEffectType.ShockwavePush
                ? Color.cyan
                : (_specialEffect == WeaponSpecialEffect.FrostSlow ? new Color(0.45f, 0.92f, 1f) : new Color(1f, 0.55f, 0.15f));
            SpawnExplosionFlash(center, _explosionRadius, flashCol);
            SpawnImpactSparks(center, Vector2.right, flashCol, 10);
            SoundLibrary.PlaySpatial("explosion", center, 44f, 0.82f, 0.06f);
            GameManager.Instance?.NotifyGunfire(center, 36f, _owner);

            if (GameManager.Instance != null && GameManager.Instance.LocalPlayer != null)
            {
                float dLocal = Vector2.Distance(center, GameManager.Instance.LocalPlayer.transform.position);
                if (dLocal < 18f)
                {
                    float shake = Mathf.Clamp01(1f - dLocal / 18f) * 0.35f;
                    GameManager.Instance.LocalPlayer.GetComponent<PlayerController>()?.AddCameraShake(shake);
                }
            }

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

                    if (_specialEffect == WeaponSpecialEffect.Burn)
                        ce.ApplyBurn(Mathf.Max(6f, _specialPower), 3.5f, _owner);
                    else if (_specialEffect == WeaponSpecialEffect.FrostSlow)
                        ce.ApplyFrostSlow(0.45f, 3.0f);
                }

                var shield = h.GetComponent<DeployableShield>();
                if (shield != null) shield.TakeDamage(_damage * _structureMult * falloff);

                var prop = h.GetComponent<DestructibleProp>();
                if (prop != null) prop.TakeDamage(_damage * _structureMult * falloff);
            }

            if (_specialEffect == WeaponSpecialEffect.Burn)
                SpawnFirePatch(center, _explosionRadius * 0.85f, _owner, Mathf.Max(8f, _specialPower));

            if (_specialEffect == WeaponSpecialEffect.ClusterBomb)
            {
                for (int b = 0; b < 4; b++)
                {
                    float ang = (b * 90f + Random.Range(-20f, 20f)) * Mathf.Deg2Rad;
                    Vector2 subDir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                    SpawnGrenade(_owner, center + subDir * 0.4f, subDir, Random.Range(7f, 10.5f), _damage * 0.45f, 0.55f, 2.5f, 3.2f, _structureMult, _selfDamageFactor, GrenadeEffectType.FragExplosion, WeaponSpecialEffect.None, 0f);
                }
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
            smoke.tag = "Obstacle";
            var sr = smoke.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralAssetFactory.SoftGlowSprite;
            sr.color = new Color(0.75f, 0.78f, 0.82f, 0.88f);
            sr.sortingOrder = 28;
            smoke.transform.localScale = new Vector3(radius * 2.1f, radius * 2.1f, 1f);

            var col = smoke.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.42f;

            Destroy(smoke, 9.5f);
        }

        private void SpawnFirePatch(Vector2 pos, float radius, CharacterEntity owner, float dps)
        {
            GameObject fire = new GameObject("MolotovFirePatch");
            fire.transform.position = pos;
            var sr = fire.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralAssetFactory.SoftGlowSprite;
            sr.color = new Color(1f, 0.42f, 0.08f, 0.72f);
            sr.sortingOrder = 6;
            fire.transform.localScale = new Vector3(radius * 2f, radius * 2f, 1f);

            var zone = fire.AddComponent<FireHazardZone>();
            zone.Initialize(owner, radius, dps, 4.5f);
        }
    }

    public class FireHazardZone : MonoBehaviour
    {
        private CharacterEntity _owner;
        private float _radius;
        private float _dps;
        private float _lifeLeft;
        private float _tickTimer;
        private SpriteRenderer _sr;

        public void Initialize(CharacterEntity owner, float radius, float dps, float duration)
        {
            _owner = owner;
            _radius = radius;
            _dps = dps;
            _lifeLeft = duration;
            _sr = GetComponent<SpriteRenderer>();
        }

        private void Update()
        {
            _lifeLeft -= Time.deltaTime;
            if (_lifeLeft <= 0f)
            {
                Destroy(gameObject);
                return;
            }

            if (_sr != null)
            {
                float alpha = Mathf.Clamp01(_lifeLeft / 1.5f) * (0.58f + Mathf.Sin(Time.time * 14f) * 0.14f);
                _sr.color = new Color(1f, 0.42f, 0.08f, alpha);
            }

            _tickTimer -= Time.deltaTime;
            if (_tickTimer > 0f) return;
            _tickTimer = 0.35f;

            Collider2D[] cols = Physics2D.OverlapCircleAll(transform.position, _radius);
            for (int i = 0; i < cols.Length; i++)
            {
                var ce = cols[i].GetComponent<CharacterEntity>();
                if (ce != null && ce.IsAlive)
                    ce.ApplyBurn(_dps, 2.0f, _owner);

                var prop = cols[i].GetComponent<DestructibleProp>();
                if (prop != null)
                    prop.TakeDamage(_dps * 0.4f);
            }
        }
    }

    /// <summary>
    /// Lightweight self-destroying 2D particle for sparks and ejected shell casings.
    /// </summary>
    public class QuickParticle : MonoBehaviour
    {
        public Vector2 velocity;
        public float angularVelocity;
        public float drag = 6f;
        public float lifetime = 0.25f;

        private float _age;
        private SpriteRenderer _sr;
        private Color _startColor;

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
            if (_sr != null) _startColor = _sr.color;
        }

        private void Update()
        {
            _age += Time.deltaTime;
            if (_age >= lifetime)
            {
                Destroy(gameObject);
                return;
            }

            transform.position += (Vector3)(velocity * Time.deltaTime);
            velocity = Vector2.Lerp(velocity, Vector2.zero, Time.deltaTime * drag);
            if (Mathf.Abs(angularVelocity) > 0.01f)
                transform.Rotate(0f, 0f, angularVelocity * Time.deltaTime);

            if (_sr != null)
            {
                Color c = _startColor;
                c.a = _startColor.a * (1f - _age / lifetime);
                _sr.color = c;
            }
        }
    }
}
