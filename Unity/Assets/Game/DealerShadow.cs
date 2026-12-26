using UnityEngine;
using UnityEngine.UI;

namespace Dealer
{
    public sealed class DealerShadow : MaskableGraphic
    {
        Vector2 left,right,hand,deck;
        public void SetAnchors(Vector2 a,Vector2 b,Vector2 c,Vector2 d)
        {
            raycastTarget=false;
            left=a;right=b;hand=c;deck=d;
            SetVerticesDirty();
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            float size=rectTransform.rect.width;
            void Cast(Vector2 position,float radius,float alpha)
            {
                float ground=Mathf.Clamp(position.y-.051f,-.463f,-.423f);
                var point=new Vector2(position.x,ground)*size;
                var ink=new Color(.08f,.019f,.032f);
                WinLight.Bloom(vh,point,size*radius,size*.035f,ink,alpha*.7f);
                WinLight.Bloom(vh,point,size*radius*.83f,size*.015f,ink,alpha);
            }
            Cast(left,.111f,.45f);Cast(right,.111f,.45f);
            Cast(Vector2.Lerp(left,hand,.6f),.178f,.32f);
            Cast(Vector2.Lerp(right,deck,.6f),.178f,.32f);
            Cast((hand+deck)*.5f,.19f,.51f);
        }
    }
}
