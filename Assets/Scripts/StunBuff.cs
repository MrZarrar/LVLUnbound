using System.Collections;
using UnityEngine;


public class StunBuff : MonoBehaviour
{
    public bool IsActive { get; private set; }
    public float SlowAmount { get; private set; }
    public float EffectDuration { get; private set; }

    private Coroutine _buffCoroutine;
    private GameObject _weaponVfxInstance;


    public void Activate(float duration, float slowAmount, float effectDuration, GameObject weaponVfxPrefab, Transform weaponTransform)
    {
        SlowAmount     = slowAmount;
        EffectDuration = effectDuration;

        if (_buffCoroutine != null)
            StopCoroutine(_buffCoroutine);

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
