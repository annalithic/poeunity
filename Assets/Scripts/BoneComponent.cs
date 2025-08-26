using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using PoeFormats;

public class BoneComponent : MonoBehaviour
{
    public int i;

    [SerializeField]
    float[] rotationTimes;

    [SerializeField]
    Quaternion[] rotations;

    [SerializeField]
    float[] positionTimes;

    [SerializeField]
    Vector3[] positions;

    public void SetData(AstTrack a) {
        rotationTimes = new float[a.rotationKeys.Length];
        rotations = new Quaternion[rotationTimes.Length];
        for (int i = 0; i < a.rotationKeys.Length; i++) {
            float[] f = a.rotationKeys[i];
            rotationTimes[i] = f[0];
            rotations[i] = new Quaternion(f[1], f[2], f[3], f[4]);
        }

        positionTimes = new float[a.positionKeys.Length];
        positions = new Vector3[positionTimes.Length];
        for (int i = 0; i < a.positionKeys.Length; i++) {
            float[] f = a.positionKeys[i];
            positionTimes[i] = f[0];
            positions[i] = new Vector3(f[1], f[2], f[3]);
        }
    }

    public void UpdateAnim(float t) {
        var (posIdx, posLerp) = GetLerpValue(t, positionTimes);
        var (rotIdx, rotLerp) = GetLerpValue(t, rotationTimes);
        transform.SetLocalPositionAndRotation(
            Vector3.Lerp(positions[posIdx - 1], positions[posIdx], posLerp),
            Quaternion.Lerp(rotations[rotIdx - 1], rotations[rotIdx], rotLerp)
            );
    }

    //todo binary search?
    ( int idx, float lerp ) GetLerpValue(float t, float[] times) {
        int i = 1;
        while( i < times.Length - 1 && times[i] < t) {
            i++;
        }
        float lerpValue = (t - times[i - 1]) / (times[i] - times[i - 1]);
        return (i, lerpValue);
    }
}
