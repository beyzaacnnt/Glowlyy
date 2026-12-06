using UnityEngine;



public static class SkinPatchMath
{
    public static float PatchAlpha(float skin, int index, int count, float clearAt)
    {
        float visible = (1f - Mathf.Clamp01(skin / clearAt)) * count;
        float pimpleAlpha = Mathf.Clamp01(visible - index);
        return 1f - pimpleAlpha;
    }
}