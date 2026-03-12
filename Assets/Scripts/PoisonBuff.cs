using System.Collections;
using UnityEngine;



public class PoisonBuff : MonoBehaviour
{
    public bool IsActive { get; private set; }
    public float DamagePerSecond { get; private set; }
    public float EffectDuration { get; private set; }

    private Coroutine _buffCoroutine;
    private GameObject _weaponVfxInstance;


    public void Activate(float duration, float dps, float effectDuration, GameObject weaponVfxPrefab, Transform weaponTransform)
    {
        DamagePerSecond = dps;
        EffectDuration  = effectDuration;

        if (_buffCoroutine != null)
            StopCoroutine(_buffCoroutine);

        // Destroy any existing weapon VFX before re-spawning (handles refresh).
        if (_weaponVfxInstance != null)
            Destroy(_weaponVfxInstance);

        if (weaponVfxPrefab != null && weaponTransform != null)
        {
            _weaponVfxInstance = Instantiate(weaponVfxPrefab, weaponTransform);
            _weaponVfxInstance.transform.localPosition = Vector3.zero;
            _weaponVfxInstance.transform.localRotation = Quaternion.identity;
        }

        _buffCoroutine = StartCoroutine(BuffRoutine(duration));
    }

    private IEnumerator BuffRoutine(float duration)
    {
        IsActive = true;
        yield return new WaitForSeconds(duration);
        IsActive = false;

        if (_weaponVfxInstance != null)
            Destroy(_weaponVfxInstance);

        Destroy(this);
    }
}
