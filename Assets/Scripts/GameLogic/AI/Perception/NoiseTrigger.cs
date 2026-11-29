using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class NoiseTrigger : MonoBehaviour
{
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Space))
        {
            MakeNoise(transform.position);
        }
    }

    public void MakeNoise(Vector3 pos)
    {
        var noiseSys = GameRoot.Instance.GamePlay?.NoiseSystem;
        if (noiseSys == null)
        {
            return;
        }
        noiseSys.TriggerNoise(pos);
    }
}
