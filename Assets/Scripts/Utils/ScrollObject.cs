using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class ScrollObject : MonoBehaviour
{
    [SerializeField] SpriteRenderer[] objSpriteRenderers = null;
    [SerializeField] Transform[] backgroundObjs = null;
    [SerializeField] Transform[] shadowObjs = null;

    const float backGroundObjStartX = 17f;
    const float backGroundObjEndX = -17f;

    const float floorGroundObjStartX = 57.85f;
    const float floorGroundObjEndX = -36f;


    private void FixedUpdate()
    {
        for (int i = 0; i < backgroundObjs.Length; i++)
        {
            backgroundObjs[i].transform.position += Vector3.left * 0.5f * Time.fixedDeltaTime;
            if (backgroundObjs[i].transform.position.x <= floorGroundObjEndX)
            {
                backgroundObjs[i].transform.position = new Vector2(floorGroundObjStartX, 10.21f);
            }
        }
        for (int i = 0; i < shadowObjs.Length; i++)
        {
            shadowObjs[i].transform.position += Vector3.left * 0.8f * Time.fixedDeltaTime;
            if (shadowObjs[i].transform.position.x <= floorGroundObjEndX)
            {
                // -1.8f ~ -8f
                shadowObjs[i].transform.position = new Vector2(floorGroundObjStartX, Random.Range(-1.8f, -8f));

                float ran = Random.Range(1, 1.5f);
                shadowObjs[i].transform.localScale = new Vector2(ran, ran);
            }
        }
    }
}
