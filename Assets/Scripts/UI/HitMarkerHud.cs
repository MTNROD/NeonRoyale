using NeonRoyale.Combat;
using NeonRoyale.Player;
using UnityEngine;
using UnityEngine.UI;

namespace NeonRoyale.UI
{
    public sealed class HitMarkerHud : MonoBehaviour
    {
        private const float ChargeBarWidth = 186f;
        private const float ChargeBarHeight = 7f;
        private const float HitSegmentLength = 22f;
        private const float HitSegmentThickness = 3f;
        private const float WeaponStatusTimerWidth = 116f;
        private const int AudioSampleRate = 44100;
        private static readonly Vector2 EliminationHudPosition = new Vector2(0f, 72f);
        private static readonly Vector2 EliminationHudSize = new Vector2(240f, 42f);
        private static readonly Vector2 AmmoWarningPosition = new Vector2(0f, -132f);
        private static readonly Vector2 AmmoWarningSize = new Vector2(220f, 22f);
        private static readonly Vector2 CriticalHealthPosition = new Vector2(0f, -160f);
        private static readonly Vector2 CriticalHealthSize = new Vector2(240f, 24f);

        [SerializeField] private Text hitMarkerLabel;
        [SerializeField] private Text damageLabel;
        [SerializeField] private Text ammoWarningLabel;
        [SerializeField] private GameObject hitMarkerRoot;
        [SerializeField] private GameObject eliminationRoot;
        [SerializeField] private Image eliminationBack;
        [SerializeField] private Image eliminationAccent;
        [SerializeField] private Text eliminationLabel;
        [SerializeField] private Text eliminationDetailLabel;
        [SerializeField] private GameObject weaponStatusRoot;
        [SerializeField] private Image weaponStatusBack;
        [SerializeField] private Image weaponStatusAccent;
        [SerializeField] private Image weaponStatusTimerFill;
        [SerializeField] private Text weaponStatusTitle;
        [SerializeField] private Text weaponStatusDetail;
        [SerializeField] private Image incomingDamageFlash;
        [SerializeField] private GameObject damageDirectionRoot;
        [SerializeField] private Image damageDirectionBack;
        [SerializeField] private Image damageDirectionBar;
        [SerializeField] private Text criticalHealthLabel;
        [SerializeField] private GameObject chargeRoot;
        [SerializeField] private Image chargeBack;
        [SerializeField] private Image chargeFill;
        [SerializeField] private Text chargeTierLabel;
        [SerializeField] private Text chargeStateLabel;
        [SerializeField] private float visibleDuration = 0.14f;
        [SerializeField] private float damageVisibleDuration = 0.48f;
        [SerializeField] private float eliminationVisibleDuration = 0.95f;
        [SerializeField] private float weaponStatusVisibleDuration = 0.86f;
        [SerializeField] private float incomingDamageVisibleDuration = 0.5f;
        [SerializeField] private float damageDirectionRadius = 128f;

        private static AudioClip eliminationClip;
        private static AudioClip statusClip;
        private static AudioClip warningClip;
        private Canvas canvas;
        private GameObject runtimeRoot;
        private RectTransform chargeFillRect;
        private RectTransform weaponStatusTimerRect;
        private RectTransform damageDirectionRect;
        private AudioSource uiAudioSource;
        private readonly Image[] hitMarkerSegments = new Image[4];
        private readonly Image[] chargeTicks = new Image[3];
        private WeaponLoadout loadout;
        private EnergyWeapon weapon;
        private SimpleHealth localHealth;
        private SimpleHealth subscribedLocalHealth;
        private float hitHideTime;
        private float damageHideTime;
        private float eliminationHideTime;
        private float weaponStatusHideTime;
        private float incomingDamageHideTime;
        private float incomingDamageAmount;
        private float incomingDamageResolvedDuration;
        private float incomingDamagePower;
        private bool incomingDamageCritical;
        private float chargeTierPulseUntil;
        private int lastChargeMultiplier = 1;
        private float hitMarkerPower;
        private Color hitColor = Color.white;
        private Color eliminationColor = Color.white;
        private Color weaponStatusColor = Color.white;
        private Vector2 incomingDamageDirection = Vector2.up;
        private bool hasIncomingDamageDirection;
        private string currentAmmoWarningMessage;
        private string lastChargeTierText;
        private string lastChargeStateText;

        private void OnEnable()
        {
            CombatFeedbackEvents.HitConfirmed += ShowSimpleHit;
            CombatFeedbackEvents.HitConfirmedDetailed += ShowDetailedHit;
            CombatFeedbackEvents.EliminationConfirmed += ShowElimination;
            CombatFeedbackEvents.WeaponEquipped += ShowWeaponEquipped;
            CombatFeedbackEvents.Reloaded += ShowReloadFeedback;
            CombatFeedbackEvents.AmmoPickedUp += ShowAmmoPickupFeedback;
            EnsureHud();
            HideHit();
            HideDamage();
            HideElimination();
            HideWeaponStatus();
            HideIncomingDamage();
        }

        private void OnDisable()
        {
            CombatFeedbackEvents.HitConfirmed -= ShowSimpleHit;
            CombatFeedbackEvents.HitConfirmedDetailed -= ShowDetailedHit;
            CombatFeedbackEvents.EliminationConfirmed -= ShowElimination;
            CombatFeedbackEvents.WeaponEquipped -= ShowWeaponEquipped;
            CombatFeedbackEvents.Reloaded -= ShowReloadFeedback;
            CombatFeedbackEvents.AmmoPickedUp -= ShowAmmoPickupFeedback;
            UnsubscribeLocalHealth();
        }

        private void OnDestroy()
        {
            UnsubscribeLocalHealth();
            if (runtimeRoot != null)
            {
                Destroy(runtimeRoot);
            }
        }

        private void Update()
        {
            EnsureHud();
            ResolveLocalCombatReferences();
            UpdateHitMarker();
            UpdateDamageNumber();
            UpdateEliminationBanner();
            UpdateWeaponStatus();
            UpdateIncomingDamageFeedback();
            UpdateCriticalHealthWarning();
            UpdateAmmoWarning();
            UpdateChargeHud();
        }

        private void ShowSimpleHit()
        {
            bool segmentHitVisible = hitMarkerRoot != null && hitMarkerRoot.activeSelf;
            bool textHitVisible = hitMarkerLabel != null && hitMarkerLabel.enabled;
            if (!segmentHitVisible && !textHitVisible)
            {
                hitColor = Color.white;
                hitMarkerPower = 0f;
            }

            ShowHitMarker();
        }

        private void ShowDetailedHit(CombatFeedbackEvents.HitFeedback feedback)
        {
            hitColor = ResolveHitColor(feedback);
            hitMarkerPower = ResolveHitPower(feedback);
            ShowHitMarker();
            ShowDamageNumber(feedback);
        }

        private void ShowHitMarker()
        {
            EnsureHud();
            if (!HasHitMarkerSegments() && hitMarkerLabel == null)
            {
                return;
            }

            if (hitMarkerRoot != null && HasHitMarkerSegments())
            {
                hitMarkerRoot.SetActive(true);
                for (int i = 0; i < hitMarkerSegments.Length; i++)
                {
                    if (hitMarkerSegments[i] != null)
                    {
                        hitMarkerSegments[i].enabled = true;
                    }
                }

                if (hitMarkerLabel != null)
                {
                    hitMarkerLabel.enabled = false;
                }
            }
            else
            {
                hitMarkerLabel.text = "X";
                hitMarkerLabel.enabled = true;
            }

            hitHideTime = Time.time + visibleDuration;
        }

        private void ShowDamageNumber(CombatFeedbackEvents.HitFeedback feedback)
        {
            if (damageLabel == null)
            {
                return;
            }

            int damage = Mathf.RoundToInt(feedback.Damage);
            damageLabel.text = BuildDamageText(feedback, damage);
            damageLabel.color = ResolveHitColor(feedback);
            damageLabel.enabled = true;
            damageLabel.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(0f, 12f, hitMarkerPower), Mathf.Lerp(42f, 48f, hitMarkerPower));
            damageHideTime = Time.time + damageVisibleDuration + hitMarkerPower * 0.16f;
        }

        private void ShowElimination(CombatFeedbackEvents.EliminationFeedback feedback)
        {
            EnsureHud();
            if (eliminationRoot == null || eliminationLabel == null || eliminationDetailLabel == null)
            {
                return;
            }

            NormalizeEliminationHudLayout();
            eliminationColor = ResolveEliminationColor(feedback);
            eliminationLabel.text = "ELIMINADO";
            eliminationDetailLabel.text = BuildEliminationDetail(feedback);
            eliminationRoot.SetActive(true);
            eliminationHideTime = Time.time + eliminationVisibleDuration;
            PlayEliminationSound();
        }

        private void ShowWeaponEquipped(CombatFeedbackEvents.WeaponEquipFeedback feedback)
        {
            string title;
            if (!feedback.HadPreviousWeapon)
            {
                title = "ARMA EQUIPADA";
            }
            else if (feedback.IsUpgrade)
            {
                title = "MEJORA DE ARMA";
            }
            else if (feedback.IsEmergencyDowngrade)
            {
                title = "CAMBIO DE EMERGENCIA";
            }
            else
            {
                title = "ARMA CAMBIADA";
            }

            string rarity = LootRarityStyle.GetDisplayName(feedback.Rarity);
            string detail = feedback.HadPreviousWeapon
                ? LootRarityStyle.GetDisplayName(feedback.PreviousRarity) + " > " + rarity + "  |  " + feedback.MagazineAmmo + "/" + feedback.ReserveAmmo
                : rarity + "  |  " + feedback.MagazineAmmo + "/" + feedback.ReserveAmmo;
            ShowWeaponStatus(title, detail, LootRarityStyle.GetColor(feedback.Rarity), true);
        }

        private void ShowReloadFeedback(CombatFeedbackEvents.ReloadFeedback feedback)
        {
            Color color = feedback.Success ? BlasterAmmoDefinition.PrimaryColor : new Color(1f, 0.32f, 0.18f);
            string detail = feedback.Success
                ? "+" + feedback.Loaded + "  |  " + feedback.MagazineAmmo + "/" + feedback.ReserveAmmo
                : feedback.MagazineAmmo + "/" + feedback.ReserveAmmo;
            ShowWeaponStatus(feedback.Message, detail, color, feedback.Success);
        }

        private void ShowAmmoPickupFeedback(CombatFeedbackEvents.AmmoPickupFeedback feedback)
        {
            Color color = feedback.Success ? BlasterAmmoDefinition.PrimaryColor : new Color(1f, 0.32f, 0.18f);
            string title = feedback.Success ? feedback.Message : feedback.Message;
            string detail = "Reserva " + feedback.ReserveAmmo + "/" + feedback.MaxReserveAmmo;
            if (feedback.Success && feedback.StackRemaining > 0)
            {
                detail += "  |  Suelo " + feedback.StackRemaining;
            }

            ShowWeaponStatus(title, detail, color, feedback.Success);
        }

        private void ShowWeaponStatus(string title, string detail, Color color, bool success)
        {
            EnsureHud();
            if (weaponStatusRoot == null || weaponStatusTitle == null || weaponStatusDetail == null)
            {
                return;
            }

            weaponStatusColor = color;
            weaponStatusTitle.text = title;
            weaponStatusDetail.text = detail;
            weaponStatusRoot.SetActive(true);
            weaponStatusHideTime = Time.time + weaponStatusVisibleDuration;
            PlayStatusSound(success);
        }

        private void UpdateHitMarker()
        {
            bool hasSegments = HasHitMarkerSegments() && hitMarkerRoot != null && hitMarkerRoot.activeSelf;
            bool hasLabel = hitMarkerLabel != null && hitMarkerLabel.enabled;
            if (!hasSegments && !hasLabel)
            {
                return;
            }

            float normalized = Mathf.InverseLerp(hitHideTime - visibleDuration, hitHideTime, Time.time);
            if (Time.time >= hitHideTime)
            {
                HideHit();
                return;
            }

            Color color = hitColor;
            color.a = Mathf.Lerp(Mathf.Lerp(0.95f, 1f, hitMarkerPower), 0f, normalized);
            if (hasSegments)
            {
                ApplyHitMarkerSegments(color, normalized);
            }
            else if (hitMarkerLabel != null)
            {
                hitMarkerLabel.color = color;
                hitMarkerLabel.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.35f + hitMarkerPower * 0.42f, 0.88f, normalized);
            }
        }

        private void UpdateDamageNumber()
        {
            if (damageLabel == null || !damageLabel.enabled)
            {
                return;
            }

            float normalized = Mathf.InverseLerp(damageHideTime - damageVisibleDuration, damageHideTime, Time.time);
            if (Time.time >= damageHideTime)
            {
                HideDamage();
                return;
            }

            Color color = damageLabel.color;
            color.a = Mathf.Lerp(1f, 0f, normalized);
            damageLabel.color = color;
            Vector2 start = new Vector2(Mathf.Lerp(0f, 12f, hitMarkerPower), Mathf.Lerp(42f, 48f, hitMarkerPower));
            Vector2 end = new Vector2(Mathf.Lerp(0f, 20f, hitMarkerPower), Mathf.Lerp(78f, 92f, hitMarkerPower));
            damageLabel.rectTransform.anchoredPosition = Vector2.Lerp(start, end, normalized);
            damageLabel.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.1f + hitMarkerPower * 0.24f, 0.92f, normalized);
        }

        private void UpdateEliminationBanner()
        {
            if (eliminationRoot == null || !eliminationRoot.activeSelf)
            {
                return;
            }

            float normalized = Mathf.InverseLerp(eliminationHideTime - eliminationVisibleDuration, eliminationHideTime, Time.time);
            if (Time.time >= eliminationHideTime)
            {
                HideElimination();
                return;
            }

            float intro = Mathf.Clamp01(normalized / 0.14f);
            float alpha = normalized > 0.72f ? Mathf.Lerp(1f, 0f, Mathf.InverseLerp(0.72f, 1f, normalized)) : 1f;
            float pulse = 1f + Mathf.Sin(Time.unscaledTime * 22f) * 0.01f * (1f - normalized);
            eliminationRoot.transform.localScale = Vector3.one * Mathf.Lerp(1.06f, pulse, intro);

            if (eliminationBack != null)
            {
                eliminationBack.color = new Color(0.012f, 0.016f, 0.036f, 0.68f * alpha);
            }

            if (eliminationAccent != null)
            {
                Color accent = eliminationColor;
                accent.a = 0.78f * alpha;
                eliminationAccent.color = accent;
            }

            if (eliminationLabel != null)
            {
                Color labelColor = eliminationColor;
                labelColor.a = alpha;
                eliminationLabel.color = labelColor;
            }

            if (eliminationDetailLabel != null)
            {
                eliminationDetailLabel.color = new Color(1f, 1f, 1f, 0.78f * alpha);
            }
        }

        private void UpdateWeaponStatus()
        {
            if (weaponStatusRoot == null || !weaponStatusRoot.activeSelf)
            {
                return;
            }

            float normalized = Mathf.InverseLerp(weaponStatusHideTime - weaponStatusVisibleDuration, weaponStatusHideTime, Time.time);
            if (Time.time >= weaponStatusHideTime)
            {
                HideWeaponStatus();
                return;
            }

            float intro = Mathf.Clamp01(normalized / 0.14f);
            float outro = normalized > 0.74f ? Mathf.InverseLerp(0.74f, 1f, normalized) : 0f;
            float alpha = 1f - outro;
            weaponStatusRoot.transform.localScale = Vector3.one * Mathf.Lerp(1.035f, 1f, intro);

            if (weaponStatusBack != null)
            {
                weaponStatusBack.color = new Color(0.012f, 0.018f, 0.038f, 0.68f * alpha);
            }

            if (weaponStatusAccent != null)
            {
                Color accent = weaponStatusColor;
                accent.a = 0.76f * alpha;
                weaponStatusAccent.color = accent;
            }

            if (weaponStatusTitle != null)
            {
                Color titleColor = Color.Lerp(weaponStatusColor, Color.white, 0.18f);
                titleColor.a = alpha;
                weaponStatusTitle.color = titleColor;
            }

            if (weaponStatusDetail != null)
            {
                weaponStatusDetail.color = new Color(1f, 1f, 1f, 0.66f * alpha);
            }

            if (weaponStatusTimerFill != null && weaponStatusTimerRect != null)
            {
                Color fill = weaponStatusColor;
                fill.a = 0.58f * alpha;
                weaponStatusTimerFill.color = fill;
                weaponStatusTimerRect.sizeDelta = new Vector2(Mathf.Lerp(WeaponStatusTimerWidth, 0f, normalized), 2f);
            }
        }

        private void UpdateIncomingDamageFeedback()
        {
            bool flashVisible = incomingDamageFlash != null && incomingDamageFlash.enabled;
            bool directionVisible = damageDirectionRoot != null && damageDirectionRoot.activeSelf;
            if (!flashVisible && !directionVisible)
            {
                return;
            }

            float duration = Mathf.Max(0.01f, incomingDamageResolvedDuration);
            float normalized = Mathf.InverseLerp(incomingDamageHideTime - duration, incomingDamageHideTime, Time.time);
            if (Time.time >= incomingDamageHideTime)
            {
                HideIncomingDamage();
                return;
            }

            float severity = Mathf.Clamp01(incomingDamagePower);
            float alpha = Mathf.Lerp(0.08f, 0.24f, severity) * (1f - normalized);
            if (incomingDamageFlash != null)
            {
                Color flashColor = incomingDamageCritical
                    ? new Color(1f, 0.04f, 0.34f, alpha)
                    : new Color(1f, 0.04f, 0.11f, alpha);
                incomingDamageFlash.color = flashColor;
            }

            if (damageDirectionRoot != null && damageDirectionRoot.activeSelf && hasIncomingDamageDirection)
            {
                if (damageDirectionRect == null)
                {
                    damageDirectionRect = damageDirectionRoot.GetComponent<RectTransform>();
                }

                if (damageDirectionRect != null)
                {
                    damageDirectionRect.anchoredPosition = incomingDamageDirection * Mathf.Lerp(damageDirectionRadius * 0.92f, damageDirectionRadius, severity);
                    float angle = Mathf.Atan2(incomingDamageDirection.x, incomingDamageDirection.y) * Mathf.Rad2Deg;
                    damageDirectionRect.localRotation = Quaternion.Euler(0f, 0f, -angle);
                }

                Color back = new Color(0.12f, 0.015f, 0.035f, 0.46f * (1f - normalized));
                Color front = incomingDamageCritical
                    ? new Color(1f, 0.12f, 0.48f, Mathf.Lerp(0.98f, 0f, normalized))
                    : new Color(1f, 0.16f, 0.18f, Mathf.Lerp(0.9f, 0f, normalized));
                if (damageDirectionBack != null)
                {
                    damageDirectionBack.color = back;
                    damageDirectionBack.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.04f + severity * 0.12f, 0.9f, normalized);
                }

                if (damageDirectionBar != null)
                {
                    damageDirectionBar.color = front;
                    damageDirectionBar.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.02f + severity * 0.14f, 0.82f, normalized);
                }
            }
        }

        private void UpdateCriticalHealthWarning()
        {
            if (criticalHealthLabel == null)
            {
                return;
            }

            bool critical = localHealth != null && localHealth.IsAlive && localHealth.NormalizedHealth <= 0.25f;
            if (criticalHealthLabel.enabled != critical)
            {
                criticalHealthLabel.enabled = critical;
            }

            if (!critical)
            {
                return;
            }

            float pulse = 0.68f + Mathf.Sin(Time.unscaledTime * 7.8f) * 0.24f;
            criticalHealthLabel.color = new Color(1f, 0.18f, 0.16f, Mathf.Clamp01(pulse));
        }

        private void UpdateAmmoWarning()
        {
            if (ammoWarningLabel == null)
            {
                return;
            }

            if (loadout == null || !loadout.HasWeapon)
            {
                HideAmmoWarning();
                return;
            }

            string message = null;
            Color color = Color.white;
            if (loadout.CurrentMagazineAmmo <= 0 && loadout.ReserveAmmo <= 0)
            {
                message = "SIN MUNICION";
                color = new Color(1f, 0.18f, 0.12f);
            }
            else if (loadout.CurrentMagazineAmmo <= 0)
            {
                message = "RECARGAR";
                color = new Color(1f, 0.72f, 0.08f);
            }
            else if (loadout.CurrentMagazineAmmo <= Mathf.Max(3, Mathf.CeilToInt(loadout.MaxMagazineAmmo * 0.2f)))
            {
                message = "CARGADOR BAJO";
                color = new Color(1f, 0.82f, 0.18f);
            }
            else if (loadout.ReserveAmmo > 0 && loadout.ReserveAmmo <= 10)
            {
                message = "RESERVA BAJA";
                color = BlasterAmmoDefinition.PrimaryColor;
            }

            if (string.IsNullOrEmpty(message))
            {
                HideAmmoWarning();
                return;
            }

            float pulse = 0.74f + Mathf.Sin(Time.unscaledTime * 8.5f) * 0.18f;
            color.a = Mathf.Clamp01(pulse);
            if (message != currentAmmoWarningMessage)
            {
                currentAmmoWarningMessage = message;
                ammoWarningLabel.text = message;
            }

            ammoWarningLabel.color = color;
            if (!ammoWarningLabel.enabled)
            {
                ammoWarningLabel.enabled = true;
            }
        }

        private void UpdateChargeHud()
        {
            bool active = weapon != null
                && weapon.IsCharging
                && loadout != null
                && loadout.HasWeapon
                && loadout.CurrentStats.ChargedShotEnabled;

            if (chargeRoot == null)
            {
                return;
            }

            if (chargeRoot.activeSelf != active)
            {
                chargeRoot.SetActive(active);
            }

            if (!active)
            {
                lastChargeMultiplier = 1;
                lastChargeTierText = null;
                lastChargeStateText = null;
                chargeRoot.transform.localScale = Vector3.one;
                return;
            }

            float seconds = weapon.CurrentChargeSeconds;
            float progress = Mathf.Clamp01(seconds / 3f);
            int multiplier = weapon.CurrentChargedDamageMultiplier;
            if (multiplier != lastChargeMultiplier && multiplier >= 4)
            {
                chargeTierPulseUntil = Time.time + 0.24f;
            }

            lastChargeMultiplier = multiplier;
            float tierPulse = Time.time < chargeTierPulseUntil ? 1.12f : 1f;
            chargeRoot.transform.localScale = Vector3.one * tierPulse;
            if (chargeFillRect != null)
            {
                chargeFillRect.sizeDelta = new Vector2(ChargeBarWidth * progress, ChargeBarHeight);
            }

            Color tierColor = GetChargeTierColor(multiplier);
            if (chargeFill != null)
            {
                chargeFill.color = tierColor;
            }

            if (chargeTierLabel != null)
            {
                string tierText = multiplier >= 12 ? "MAX x12" : multiplier >= 8 ? "ARMADO x8" : multiplier >= 4 ? "ARMADO x4" : "CARGANDO";
                if (tierText != lastChargeTierText)
                {
                    lastChargeTierText = tierText;
                    chargeTierLabel.text = tierText;
                }

                chargeTierLabel.color = tierColor;
                float pulse = Time.time < chargeTierPulseUntil ? 1.18f : 1f;
                chargeTierLabel.rectTransform.localScale = Vector3.one * pulse;
            }

            if (chargeStateLabel != null)
            {
                string stateText = multiplier >= 4
                    ? Mathf.Clamp(seconds, 0f, 3f).ToString("0.0") + "s  |  -" + multiplier
                    : Mathf.Clamp(seconds, 0f, 3f).ToString("0.0") + "s";
                if (stateText != lastChargeStateText)
                {
                    lastChargeStateText = stateText;
                    chargeStateLabel.text = stateText;
                }

                chargeStateLabel.color = new Color(1f, 1f, 1f, 0.82f);
            }

            for (int i = 0; i < chargeTicks.Length; i++)
            {
                if (chargeTicks[i] == null)
                {
                    continue;
                }

                float threshold = i + 1f;
                bool reached = seconds >= threshold;
                Color tickColor = reached ? GetChargeTierColor(i == 0 ? 4 : i == 1 ? 8 : 12) : new Color(1f, 1f, 1f, 0.34f);
                tickColor.a = reached ? 0.95f : 0.34f;
                chargeTicks[i].color = tickColor;
                chargeTicks[i].rectTransform.localScale = Vector3.one * (reached ? Mathf.Lerp(1.05f, 1.22f, Mathf.PingPong(Time.time * 5f, 1f)) : 1f);
            }
        }

        private void EnsureHud()
        {
            if (hitMarkerLabel != null
                && damageLabel != null
                && ammoWarningLabel != null
                && hitMarkerRoot != null
                && eliminationRoot != null
                && weaponStatusRoot != null
                && incomingDamageFlash != null
                && damageDirectionRoot != null
                && criticalHealthLabel != null
                && chargeRoot != null)
            {
                NormalizeEliminationHudLayout();
                NormalizeWarningHudLayout();
                return;
            }

            canvas = ResolveCanvas();
            if (canvas == null)
            {
                return;
            }

            if (runtimeRoot == null)
            {
                runtimeRoot = new GameObject("Combat Feedback Runtime HUD");
                runtimeRoot.transform.SetParent(canvas.transform, false);
                RectTransform rootRect = runtimeRoot.AddComponent<RectTransform>();
                rootRect.anchorMin = Vector2.zero;
                rootRect.anchorMax = Vector2.one;
                rootRect.offsetMin = Vector2.zero;
                rootRect.offsetMax = Vector2.zero;
            }

            if (hitMarkerLabel == null)
            {
                hitMarkerLabel = CreateText(runtimeRoot.transform, "Hit Marker", 34, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(52f, 52f));
            }

            if (hitMarkerRoot == null)
            {
                CreateHitMarkerSegments(runtimeRoot.transform);
            }

            if (damageLabel == null)
            {
                damageLabel = CreateText(runtimeRoot.transform, "Damage Number", 22, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, 42f), new Vector2(180f, 42f));
            }

            if (eliminationRoot == null)
            {
                CreateEliminationHud(runtimeRoot.transform);
            }

            if (weaponStatusRoot == null)
            {
                CreateWeaponStatusHud(runtimeRoot.transform);
            }

            if (incomingDamageFlash == null || damageDirectionRoot == null || criticalHealthLabel == null)
            {
                CreateIncomingDamageHud(runtimeRoot.transform);
            }

            if (ammoWarningLabel == null)
            {
                ammoWarningLabel = CreateText(runtimeRoot.transform, "Ammo Warning", 12, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), AmmoWarningPosition, AmmoWarningSize);
                AddTextOutline(ammoWarningLabel, new Color(0f, 0f, 0f, 0.68f), new Vector2(1f, -1f));
            }

            if (chargeRoot == null)
            {
                CreateChargeHud(runtimeRoot.transform);
            }
        }

        private void CreateChargeHud(Transform parent)
        {
            chargeRoot = new GameObject("Legendary Charge HUD");
            chargeRoot.transform.SetParent(parent, false);
            RectTransform rootRect = chargeRoot.AddComponent<RectTransform>();
            rootRect.anchorMin = new Vector2(0.5f, 0.5f);
            rootRect.anchorMax = new Vector2(0.5f, 0.5f);
            rootRect.pivot = new Vector2(0.5f, 0.5f);
            rootRect.anchoredPosition = new Vector2(0f, -88f);
            rootRect.sizeDelta = new Vector2(218f, 46f);

            chargeTierLabel = CreateText(chargeRoot.transform, "Charge Tier", 16, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.84f), Vector2.zero, new Vector2(206f, 22f));
            chargeStateLabel = CreateText(chargeRoot.transform, "Charge Seconds", 11, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.12f), Vector2.zero, new Vector2(170f, 16f));

            chargeBack = CreateImage(chargeRoot.transform, "Charge Back", new Color(0.02f, 0.018f, 0.04f, 0.86f), new Vector2(0.5f, 0.44f), new Vector2(ChargeBarWidth, ChargeBarHeight), new Vector2(0.5f, 0.5f), Vector2.zero);
            chargeFill = CreateImage(chargeRoot.transform, "Charge Fill", LootRarityStyle.GetColor(LootRarity.Legendary), new Vector2(0.5f, 0.44f), new Vector2(ChargeBarWidth, ChargeBarHeight), new Vector2(0f, 0.5f), new Vector2(-ChargeBarWidth * 0.5f, 0f));
            chargeFillRect = chargeFill.rectTransform;
            for (int i = 0; i < chargeTicks.Length; i++)
            {
                float normalized = (i + 1f) / 3f;
                float x = -ChargeBarWidth * 0.5f + ChargeBarWidth * normalized;
                chargeTicks[i] = CreateImage(chargeRoot.transform, "Charge Tier Tick " + (i + 1), new Color(1f, 1f, 1f, 0.52f), new Vector2(0.5f, 0.44f), new Vector2(2f, 15f), new Vector2(0.5f, 0.5f), new Vector2(x, 0f));
            }

            chargeRoot.SetActive(false);
        }

        private void CreateEliminationHud(Transform parent)
        {
            eliminationRoot = new GameObject("Elimination Confirmation HUD");
            eliminationRoot.transform.SetParent(parent, false);
            RectTransform rootRect = eliminationRoot.AddComponent<RectTransform>();
            rootRect.anchorMin = new Vector2(0.5f, 0.5f);
            rootRect.anchorMax = new Vector2(0.5f, 0.5f);
            rootRect.pivot = new Vector2(0.5f, 0.5f);
            rootRect.anchoredPosition = EliminationHudPosition;
            rootRect.sizeDelta = EliminationHudSize;

            eliminationBack = CreateImage(eliminationRoot.transform, "Elimination Back", new Color(0.012f, 0.016f, 0.036f, 0.7f), new Vector2(0.5f, 0.5f), new Vector2(240f, 34f), new Vector2(0.5f, 0.5f), Vector2.zero);
            eliminationAccent = CreateImage(eliminationRoot.transform, "Elimination Accent", LootRarityStyle.GetColor(LootRarity.Legendary), new Vector2(0f, 0.5f), new Vector2(3f, 34f), new Vector2(0f, 0.5f), new Vector2(0f, 0f));
            eliminationLabel = CreateText(eliminationRoot.transform, "Elimination Label", 18, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.62f), new Vector2(0f, 0f), new Vector2(204f, 22f));
            eliminationDetailLabel = CreateText(eliminationRoot.transform, "Elimination Detail", 10, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.25f), new Vector2(0f, 0f), new Vector2(204f, 16f));
            AddTextOutline(eliminationLabel, new Color(0f, 0f, 0f, 0.72f), new Vector2(1.2f, -1.2f));
            AddTextOutline(eliminationDetailLabel, new Color(0f, 0f, 0f, 0.62f), new Vector2(1f, -1f));
            NormalizeEliminationHudLayout();
            eliminationRoot.SetActive(false);
        }

        private void NormalizeEliminationHudLayout()
        {
            if (eliminationRoot == null)
            {
                return;
            }

            RectTransform rootRect = eliminationRoot.GetComponent<RectTransform>();
            if (rootRect != null)
            {
                rootRect.anchorMin = new Vector2(0.5f, 0.5f);
                rootRect.anchorMax = new Vector2(0.5f, 0.5f);
                rootRect.pivot = new Vector2(0.5f, 0.5f);
                rootRect.anchoredPosition = EliminationHudPosition;
                rootRect.sizeDelta = EliminationHudSize;
            }

            NormalizeRect(eliminationBack, new Vector2(0.5f, 0.5f), new Vector2(240f, 34f), new Vector2(0.5f, 0.5f), Vector2.zero);
            NormalizeRect(eliminationAccent, new Vector2(0f, 0.5f), new Vector2(3f, 34f), new Vector2(0f, 0.5f), Vector2.zero);
            NormalizeRect(eliminationLabel, new Vector2(0.5f, 0.62f), new Vector2(204f, 22f), new Vector2(0.5f, 0.5f), Vector2.zero);
            NormalizeRect(eliminationDetailLabel, new Vector2(0.5f, 0.25f), new Vector2(204f, 16f), new Vector2(0.5f, 0.5f), Vector2.zero);
        }

        private static void NormalizeRect(Graphic graphic, Vector2 anchor, Vector2 size, Vector2 pivot, Vector2 anchoredPosition)
        {
            if (graphic == null)
            {
                return;
            }

            RectTransform rect = graphic.rectTransform;
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.sizeDelta = size;
            rect.anchoredPosition = anchoredPosition;
        }

        private void NormalizeWarningHudLayout()
        {
            if (ammoWarningLabel != null)
            {
                ammoWarningLabel.alignment = TextAnchor.MiddleCenter;
                NormalizeRect(ammoWarningLabel, new Vector2(0.5f, 0.5f), AmmoWarningSize, new Vector2(0.5f, 0.5f), AmmoWarningPosition);
            }

            if (criticalHealthLabel != null)
            {
                criticalHealthLabel.alignment = TextAnchor.MiddleCenter;
                NormalizeRect(criticalHealthLabel, new Vector2(0.5f, 0.5f), CriticalHealthSize, new Vector2(0.5f, 0.5f), CriticalHealthPosition);
            }
        }

        private void CreateWeaponStatusHud(Transform parent)
        {
            weaponStatusRoot = new GameObject("Weapon Status HUD");
            weaponStatusRoot.transform.SetParent(parent, false);
            RectTransform rootRect = weaponStatusRoot.AddComponent<RectTransform>();
            rootRect.anchorMin = new Vector2(1f, 0.5f);
            rootRect.anchorMax = new Vector2(1f, 0.5f);
            rootRect.pivot = new Vector2(1f, 0.5f);
            rootRect.anchoredPosition = new Vector2(-20f, -100f);
            rootRect.sizeDelta = new Vector2(198f, 38f);

            weaponStatusBack = CreateImage(weaponStatusRoot.transform, "Weapon Status Back", new Color(0.012f, 0.018f, 0.038f, 0.62f), new Vector2(0.5f, 0.5f), new Vector2(198f, 30f), new Vector2(0.5f, 0.5f), Vector2.zero);
            weaponStatusAccent = CreateImage(weaponStatusRoot.transform, "Weapon Status Accent", Color.white, new Vector2(0f, 0.5f), new Vector2(3f, 30f), new Vector2(0f, 0.5f), Vector2.zero);
            weaponStatusTitle = CreateText(weaponStatusRoot.transform, "Weapon Status Title", 12, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.64f), Vector2.zero, new Vector2(170f, 16f));
            weaponStatusDetail = CreateText(weaponStatusRoot.transform, "Weapon Status Detail", 9, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.28f), Vector2.zero, new Vector2(170f, 13f));
            weaponStatusTimerFill = CreateImage(weaponStatusRoot.transform, "Weapon Status Timer", Color.white, new Vector2(0.5f, 0f), new Vector2(WeaponStatusTimerWidth, 2f), new Vector2(0f, 0.5f), new Vector2(-WeaponStatusTimerWidth * 0.5f, 4f));
            weaponStatusTimerRect = weaponStatusTimerFill.rectTransform;
            AddTextOutline(weaponStatusTitle, new Color(0f, 0f, 0f, 0.66f), new Vector2(1f, -1f));
            AddTextOutline(weaponStatusDetail, new Color(0f, 0f, 0f, 0.58f), new Vector2(1f, -1f));
            weaponStatusRoot.SetActive(false);
        }

        private void CreateIncomingDamageHud(Transform parent)
        {
            if (incomingDamageFlash == null)
            {
                incomingDamageFlash = CreateFullScreenImage(parent, "Incoming Damage Flash", new Color(1f, 0f, 0.08f, 0f));
                incomingDamageFlash.transform.SetAsFirstSibling();
                incomingDamageFlash.enabled = false;
            }

            if (damageDirectionRoot == null)
            {
                damageDirectionRoot = new GameObject("Incoming Damage Direction HUD");
                damageDirectionRoot.transform.SetParent(parent, false);
                damageDirectionRect = damageDirectionRoot.AddComponent<RectTransform>();
                damageDirectionRect.anchorMin = new Vector2(0.5f, 0.5f);
                damageDirectionRect.anchorMax = new Vector2(0.5f, 0.5f);
                damageDirectionRect.pivot = new Vector2(0.5f, 0.5f);
                damageDirectionRect.sizeDelta = new Vector2(112f, 18f);
                damageDirectionRect.anchoredPosition = Vector2.zero;

                damageDirectionBack = CreateImage(damageDirectionRoot.transform, "Damage Direction Back", new Color(0.12f, 0.015f, 0.035f, 0.46f), new Vector2(0.5f, 0.5f), new Vector2(104f, 10f), new Vector2(0.5f, 0.5f), Vector2.zero);
                damageDirectionBar = CreateImage(damageDirectionRoot.transform, "Damage Direction Bar", new Color(1f, 0.16f, 0.18f, 0.95f), new Vector2(0.5f, 0.5f), new Vector2(78f, 4f), new Vector2(0.5f, 0.5f), Vector2.zero);
                damageDirectionRoot.SetActive(false);
            }

            if (criticalHealthLabel == null)
            {
                criticalHealthLabel = CreateText(parent, "Critical Health Warning", 13, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), CriticalHealthPosition, CriticalHealthSize);
                criticalHealthLabel.text = "VIDA CRITICA";
                AddTextOutline(criticalHealthLabel, new Color(0f, 0f, 0f, 0.72f), new Vector2(1f, -1f));
                criticalHealthLabel.enabled = false;
            }

            NormalizeWarningHudLayout();
        }

        private void CreateHitMarkerSegments(Transform parent)
        {
            hitMarkerRoot = new GameObject("Neon Hit Marker");
            hitMarkerRoot.transform.SetParent(parent, false);
            RectTransform rootRect = hitMarkerRoot.AddComponent<RectTransform>();
            rootRect.anchorMin = new Vector2(0.5f, 0.5f);
            rootRect.anchorMax = new Vector2(0.5f, 0.5f);
            rootRect.pivot = new Vector2(0.5f, 0.5f);
            rootRect.sizeDelta = new Vector2(76f, 76f);
            rootRect.anchoredPosition = Vector2.zero;

            hitMarkerSegments[0] = CreateHitSegment(hitMarkerRoot.transform, "Hit Segment NW", new Vector2(-16f, 16f), 45f);
            hitMarkerSegments[1] = CreateHitSegment(hitMarkerRoot.transform, "Hit Segment NE", new Vector2(16f, 16f), -45f);
            hitMarkerSegments[2] = CreateHitSegment(hitMarkerRoot.transform, "Hit Segment SW", new Vector2(-16f, -16f), -45f);
            hitMarkerSegments[3] = CreateHitSegment(hitMarkerRoot.transform, "Hit Segment SE", new Vector2(16f, -16f), 45f);
            hitMarkerRoot.SetActive(false);
        }

        private static Image CreateHitSegment(Transform parent, string name, Vector2 anchoredPosition, float zRotation)
        {
            Image segment = CreateImage(parent, name, Color.white, new Vector2(0.5f, 0.5f), new Vector2(HitSegmentLength, HitSegmentThickness), new Vector2(0.5f, 0.5f), anchoredPosition);
            segment.rectTransform.localRotation = Quaternion.Euler(0f, 0f, zRotation);
            segment.enabled = false;
            return segment;
        }

        private void ApplyHitMarkerSegments(Color color, float normalized)
        {
            float power = Mathf.Clamp01(hitMarkerPower);
            float offset = Mathf.Lerp(20f + power * 6f, 11f + power * 2f, normalized);
            float scale = Mathf.Lerp(1.18f + power * 0.32f, 0.86f + power * 0.08f, normalized);
            SetHitSegment(0, new Vector2(-offset, offset), color, scale);
            SetHitSegment(1, new Vector2(offset, offset), color, scale);
            SetHitSegment(2, new Vector2(-offset, -offset), color, scale);
            SetHitSegment(3, new Vector2(offset, -offset), color, scale);
        }

        private void SetHitSegment(int index, Vector2 anchoredPosition, Color color, float scale)
        {
            if (index < 0 || index >= hitMarkerSegments.Length || hitMarkerSegments[index] == null)
            {
                return;
            }

            hitMarkerSegments[index].color = color;
            hitMarkerSegments[index].rectTransform.anchoredPosition = anchoredPosition;
            hitMarkerSegments[index].rectTransform.localScale = Vector3.one * scale;
        }

        private Canvas ResolveCanvas()
        {
            if (canvas != null)
            {
                return canvas;
            }

            if (hitMarkerLabel != null && hitMarkerLabel.canvas != null)
            {
                return hitMarkerLabel.canvas;
            }

            Canvas[] canvases = FindObjectsByType<Canvas>();
            Canvas fallback = null;
            for (int i = 0; i < canvases.Length; i++)
            {
                if (canvases[i] == null)
                {
                    continue;
                }

                if (canvases[i].name == "Match HUD")
                {
                    return canvases[i];
                }

                if (fallback == null && canvases[i].renderMode == RenderMode.ScreenSpaceOverlay)
                {
                    fallback = canvases[i];
                }
            }

            return fallback;
        }

        private void ResolveLocalCombatReferences()
        {
            if (loadout != null && weapon != null && localHealth != null && subscribedLocalHealth == localHealth)
            {
                return;
            }

            LocalPlayerMarker marker = FindAnyObjectByType<LocalPlayerMarker>();
            if (marker == null)
            {
                return;
            }

            if (loadout == null)
            {
                loadout = marker.GetComponent<WeaponLoadout>();
            }

            if (weapon == null)
            {
                weapon = marker.GetComponent<EnergyWeapon>();
            }

            SimpleHealth resolvedHealth = marker.GetComponent<SimpleHealth>();
            if (resolvedHealth != localHealth)
            {
                localHealth = resolvedHealth;
                SubscribeLocalHealth(localHealth);
            }
        }

        private void SubscribeLocalHealth(SimpleHealth health)
        {
            if (subscribedLocalHealth == health)
            {
                return;
            }

            UnsubscribeLocalHealth();
            subscribedLocalHealth = health;
            if (subscribedLocalHealth != null)
            {
                subscribedLocalHealth.DamagedWithContext += HandleLocalDamaged;
            }
        }

        private void UnsubscribeLocalHealth()
        {
            if (subscribedLocalHealth != null)
            {
                subscribedLocalHealth.DamagedWithContext -= HandleLocalDamaged;
                subscribedLocalHealth = null;
            }
        }

        private void HandleLocalDamaged(SimpleHealth damagedHealth, DamageEvent damageEvent)
        {
            if (damagedHealth == null || damagedHealth != localHealth || damageEvent.AppliedDamage <= 0f)
            {
                return;
            }

            incomingDamageAmount = damageEvent.AppliedDamage;
            float damageWeight = Mathf.Clamp01(incomingDamageAmount / 45f);
            float chargeWeight = Mathf.Clamp01((Mathf.Max(1, damageEvent.DamageMultiplier) - 1f) / 11f);
            incomingDamagePower = Mathf.Max(damageWeight, chargeWeight * 0.92f, damageEvent.IsCriticalHit ? 0.78f : 0f);
            incomingDamageCritical = damageEvent.IsCriticalHit || damageEvent.DamageMultiplier >= 8;
            incomingDamageResolvedDuration = Mathf.Lerp(
                incomingDamageVisibleDuration * 0.68f,
                incomingDamageVisibleDuration * (damagedHealth.IsAlive ? 1.18f : 1.5f),
                incomingDamagePower);
            incomingDamageHideTime = Time.time + incomingDamageResolvedDuration;
            if (incomingDamageFlash != null)
            {
                incomingDamageFlash.enabled = true;
            }

            hasIncomingDamageDirection = TryResolveIncomingDamageDirection(damageEvent, out incomingDamageDirection);
            if (damageDirectionRoot != null)
            {
                damageDirectionRoot.SetActive(hasIncomingDamageDirection);
            }
        }

        private bool TryResolveIncomingDamageDirection(DamageEvent damageEvent, out Vector2 direction)
        {
            direction = Vector2.up;
            if (localHealth == null)
            {
                return false;
            }

            Vector3 toSource = damageEvent.HasImpactDirection
                ? -damageEvent.ImpactDirection
                : damageEvent.Source != null
                    ? damageEvent.Source.transform.position - localHealth.transform.position
                    : Vector3.zero;
            toSource.y = 0f;
            if (toSource.sqrMagnitude <= 0.01f)
            {
                return false;
            }

            Camera mainCamera = Camera.main;
            Vector3 forward = mainCamera != null ? mainCamera.transform.forward : localHealth.transform.forward;
            Vector3 right = mainCamera != null ? mainCamera.transform.right : localHealth.transform.right;
            forward.y = 0f;
            right.y = 0f;
            if (forward.sqrMagnitude <= 0.01f || right.sqrMagnitude <= 0.01f)
            {
                return false;
            }

            forward.Normalize();
            right.Normalize();
            Vector3 horizontal = toSource.normalized;
            direction = new Vector2(Vector3.Dot(horizontal, right), Vector3.Dot(horizontal, forward));
            if (direction.sqrMagnitude <= 0.01f)
            {
                return false;
            }

            direction.Normalize();
            return true;
        }

        private static Text CreateText(Transform parent, string name, int size, TextAnchor anchor, Vector2 anchorPosition, Vector2 anchoredPosition, Vector2 dimensions)
        {
            GameObject textObject = new GameObject(name);
            textObject.transform.SetParent(parent, false);
            Text label = textObject.AddComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = size;
            label.alignment = anchor;
            label.color = Color.white;
            label.raycastTarget = false;
            RectTransform rect = label.rectTransform;
            rect.anchorMin = anchorPosition;
            rect.anchorMax = anchorPosition;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = dimensions;
            return label;
        }

        private static Image CreateFullScreenImage(Transform parent, string name, Color color)
        {
            GameObject imageObject = new GameObject(name);
            imageObject.transform.SetParent(parent, false);
            Image image = imageObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            RectTransform rect = image.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return image;
        }

        private static Image CreateImage(Transform parent, string name, Color color, Vector2 anchorPosition, Vector2 dimensions, Vector2 pivot, Vector2 anchoredPosition)
        {
            GameObject imageObject = new GameObject(name);
            imageObject.transform.SetParent(parent, false);
            Image image = imageObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            RectTransform rect = image.rectTransform;
            rect.anchorMin = anchorPosition;
            rect.anchorMax = anchorPosition;
            rect.pivot = pivot;
            rect.sizeDelta = dimensions;
            rect.anchoredPosition = anchoredPosition;
            return image;
        }

        private static void AddTextOutline(Text label, Color color, Vector2 distance)
        {
            if (label == null)
            {
                return;
            }

            Outline outline = label.gameObject.AddComponent<Outline>();
            outline.effectColor = color;
            outline.effectDistance = distance;
        }

        private static Color ResolveHitColor(CombatFeedbackEvents.HitFeedback feedback)
        {
            Color rarityColor = LootRarityStyle.GetColor(feedback.Rarity);
            float whiteMix = feedback.DamageMultiplier >= 8 ? 0.34f : feedback.DamageMultiplier >= 4 ? 0.22f : 0.08f;
            Color hotColor = feedback.IsCriticalHit ? Color.Lerp(rarityColor, new Color(1f, 0.18f, 0.12f), 0.28f) : rarityColor;
            return Color.Lerp(hotColor, Color.white, feedback.IsCriticalHit ? Mathf.Min(0.52f, whiteMix + 0.18f) : whiteMix);
        }

        private static float ResolveHitPower(CombatFeedbackEvents.HitFeedback feedback)
        {
            float multiplierWeight = feedback.DamageMultiplier >= 12 ? 1f : feedback.DamageMultiplier >= 8 ? 0.72f : feedback.DamageMultiplier >= 4 ? 0.46f : 0f;
            float damageWeight = Mathf.Clamp01(feedback.Damage / 90f);
            float criticalWeight = feedback.IsCriticalHit ? 0.34f : 0f;
            return Mathf.Clamp01(Mathf.Max(Mathf.Max(multiplierWeight, damageWeight), criticalWeight));
        }

        private static Color ResolveEliminationColor(CombatFeedbackEvents.EliminationFeedback feedback)
        {
            Color rarityColor = LootRarityStyle.GetColor(feedback.Rarity);
            float whiteMix = feedback.DamageMultiplier >= 12 ? 0.34f : feedback.DamageMultiplier >= 4 ? 0.18f : 0.08f;
            Color hotColor = feedback.IsCriticalHit ? Color.Lerp(rarityColor, new Color(1f, 0.18f, 0.12f), 0.26f) : rarityColor;
            return Color.Lerp(hotColor, Color.white, feedback.IsCriticalHit ? Mathf.Min(0.5f, whiteMix + 0.16f) : whiteMix);
        }

        private static string BuildEliminationDetail(CombatFeedbackEvents.EliminationFeedback feedback)
        {
            string target = NormalizeTargetName(feedback.TargetName);
            string zone = feedback.IsCriticalHit && !string.IsNullOrWhiteSpace(feedback.HitZoneLabel)
                ? "  |  " + feedback.HitZoneLabel
                : string.Empty;
            if (feedback.DamageMultiplier > 1)
            {
                return target + zone + "  |  x" + feedback.DamageMultiplier;
            }

            return target + zone;
        }

        private static string BuildDamageText(CombatFeedbackEvents.HitFeedback feedback, int damage)
        {
            string text = damage.ToString();
            if (feedback.IsCriticalHit && !string.IsNullOrWhiteSpace(feedback.HitZoneLabel))
            {
                text += "  " + feedback.HitZoneLabel;
            }

            if (feedback.DamageMultiplier > 1)
            {
                text += "  x" + feedback.DamageMultiplier;
            }

            return text;
        }

        private static string NormalizeTargetName(string targetName)
        {
            if (string.IsNullOrWhiteSpace(targetName))
            {
                return "RIVAL";
            }

            string normalized = targetName.Replace("(Clone)", string.Empty).Replace("Player_", string.Empty).Trim();
            if (normalized.StartsWith("Bot_"))
            {
                normalized = "BOT " + normalized.Substring(4);
            }

            return normalized.ToUpperInvariant();
        }

        private static Color GetChargeTierColor(int multiplier)
        {
            if (multiplier >= 12)
            {
                return Color.Lerp(LootRarityStyle.GetColor(LootRarity.Legendary), Color.white, 0.22f);
            }

            if (multiplier >= 8)
            {
                return Color.Lerp(LootRarityStyle.GetColor(LootRarity.Epic), Color.white, 0.16f);
            }

            if (multiplier >= 4)
            {
                return BlasterAmmoDefinition.PrimaryColor;
            }

            return new Color(1f, 1f, 1f, 0.74f);
        }

        private void HideHit()
        {
            if (hitMarkerLabel != null)
            {
                hitMarkerLabel.enabled = false;
            }

            if (hitMarkerRoot != null)
            {
                for (int i = 0; i < hitMarkerSegments.Length; i++)
                {
                    if (hitMarkerSegments[i] != null)
                    {
                        hitMarkerSegments[i].enabled = false;
                    }
                }

                hitMarkerRoot.SetActive(false);
            }
        }

        private void HideDamage()
        {
            if (damageLabel != null)
            {
                damageLabel.enabled = false;
            }
        }

        private void HideElimination()
        {
            if (eliminationRoot != null)
            {
                eliminationRoot.SetActive(false);
            }
        }

        private void HideWeaponStatus()
        {
            if (weaponStatusRoot != null)
            {
                weaponStatusRoot.SetActive(false);
            }
        }

        private void HideAmmoWarning()
        {
            currentAmmoWarningMessage = null;
            if (ammoWarningLabel != null && ammoWarningLabel.enabled)
            {
                ammoWarningLabel.enabled = false;
            }
        }

        private void HideIncomingDamage()
        {
            if (incomingDamageFlash != null)
            {
                incomingDamageFlash.enabled = false;
            }

            if (damageDirectionRoot != null)
            {
                damageDirectionRoot.SetActive(false);
            }

            hasIncomingDamageDirection = false;
            incomingDamagePower = 0f;
            incomingDamageCritical = false;
        }

        private void PlayEliminationSound()
        {
            EnsureUiAudioSource();
            AudioClip clip = GetEliminationClip();
            if (clip != null)
            {
                uiAudioSource.pitch = 1f;
                uiAudioSource.PlayOneShot(clip, 0.72f);
            }
        }

        private void PlayStatusSound(bool success)
        {
            EnsureUiAudioSource();
            AudioClip clip = success ? GetStatusClip() : GetWarningClip();
            if (clip != null)
            {
                uiAudioSource.pitch = success ? 1f : 0.88f;
                uiAudioSource.PlayOneShot(clip, success ? 0.46f : 0.55f);
            }
        }

        private void EnsureUiAudioSource()
        {
            if (uiAudioSource != null)
            {
                return;
            }

            uiAudioSource = GetComponent<AudioSource>();
            if (uiAudioSource == null)
            {
                uiAudioSource = gameObject.AddComponent<AudioSource>();
            }

            uiAudioSource.playOnAwake = false;
            uiAudioSource.spatialBlend = 0f;
            uiAudioSource.volume = 0.72f;
        }

        private static AudioClip GetEliminationClip()
        {
            if (eliminationClip != null)
            {
                return eliminationClip;
            }

            const float duration = 0.32f;
            int sampleCount = Mathf.CeilToInt(duration * AudioSampleRate);
            float[] data = new float[sampleCount];
            for (int i = 0; i < sampleCount; i++)
            {
                float t = i / (float)sampleCount;
                float envelope = Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI) * Mathf.Exp(-t * 1.8f);
                float sweep = Mathf.Lerp(520f, 1040f, Mathf.SmoothStep(0f, 1f, t));
                float tone = Mathf.Sin(sweep * Mathf.PI * 2f * i / AudioSampleRate) * 0.24f;
                tone += Mathf.Sin(sweep * 1.5f * Mathf.PI * 2f * i / AudioSampleRate) * 0.09f;
                float tick = Mathf.Exp(-Mathf.Abs(t - 0.08f) * 85f) * (Hash01(i * 23) * 2f - 1f) * 0.13f;
                data[i] = Mathf.Clamp((tone + tick) * envelope, -0.65f, 0.65f);
            }

            eliminationClip = AudioClip.Create("NR_UI_EliminationPulse", data.Length, 1, AudioSampleRate, false);
            eliminationClip.SetData(data, 0);
            return eliminationClip;
        }

        private static AudioClip GetStatusClip()
        {
            if (statusClip != null)
            {
                return statusClip;
            }

            const float duration = 0.18f;
            int sampleCount = Mathf.CeilToInt(duration * AudioSampleRate);
            float[] data = new float[sampleCount];
            for (int i = 0; i < sampleCount; i++)
            {
                float t = i / (float)sampleCount;
                float envelope = Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI) * Mathf.Exp(-t * 1.2f);
                float sweep = Mathf.Lerp(720f, 980f, Mathf.SmoothStep(0f, 1f, t));
                float tone = Mathf.Sin(sweep * Mathf.PI * 2f * i / AudioSampleRate) * 0.18f;
                tone += Mathf.Sin(sweep * 2f * Mathf.PI * 2f * i / AudioSampleRate) * 0.045f;
                float shimmer = Mathf.Exp(-Mathf.Abs(t - 0.07f) * 72f) * (Hash01(i * 19) * 2f - 1f) * 0.04f;
                data[i] = Mathf.Clamp((tone + shimmer) * envelope, -0.5f, 0.5f);
            }

            statusClip = AudioClip.Create("NR_UI_StatusConfirm", data.Length, 1, AudioSampleRate, false);
            statusClip.SetData(data, 0);
            return statusClip;
        }

        private static AudioClip GetWarningClip()
        {
            if (warningClip != null)
            {
                return warningClip;
            }

            const float duration = 0.2f;
            int sampleCount = Mathf.CeilToInt(duration * AudioSampleRate);
            float[] data = new float[sampleCount];
            for (int i = 0; i < sampleCount; i++)
            {
                float t = i / (float)sampleCount;
                float envelope = Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI) * Mathf.Exp(-t * 1.45f);
                float sweep = Mathf.Lerp(360f, 220f, Mathf.SmoothStep(0f, 1f, t));
                float tone = Mathf.Sin(sweep * Mathf.PI * 2f * i / AudioSampleRate) * 0.2f;
                float grit = (Hash01(i * 41) * 2f - 1f) * 0.035f * (1f - t);
                float click = Mathf.Exp(-t * 95f) * (Hash01(i * 7) * 2f - 1f) * 0.11f;
                data[i] = Mathf.Clamp((tone + grit + click) * envelope, -0.55f, 0.55f);
            }

            warningClip = AudioClip.Create("NR_UI_StatusWarning", data.Length, 1, AudioSampleRate, false);
            warningClip.SetData(data, 0);
            return warningClip;
        }

        private static float Hash01(int value)
        {
            float x = Mathf.Sin(value * 12.9898f) * 43758.5453f;
            return x - Mathf.Floor(x);
        }

        private bool HasHitMarkerSegments()
        {
            for (int i = 0; i < hitMarkerSegments.Length; i++)
            {
                if (hitMarkerSegments[i] == null)
                {
                    return false;
                }
            }

            return true;
        }
    }
}
