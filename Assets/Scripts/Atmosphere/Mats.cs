using UnityEngine;

// Paylaşılan malzemeler. Unlit: 2D ışıklardan etkilenmeyen (karanlıkta da parlak) sprite malzemesi.
public static class Mats
{
    static Material unlit;
    static Material lit;

    public static Material Unlit
    {
        get
        {
            if (unlit == null)
            {
                var sh = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                unlit = sh != null ? new Material(sh) : null;
            }
            return unlit;
        }
    }

    public static Material Lit
    {
        get
        {
            if (lit == null)
            {
                var sh = Shader.Find("Universal Render Pipeline/2D/Sprite-Lit-Default");
                lit = sh != null ? new Material(sh) : null;
            }
            return lit;
        }
    }
}
