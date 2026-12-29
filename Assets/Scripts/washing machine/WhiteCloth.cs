using System.Collections;
using UnityEngine;
using static UnityEngine.GraphicsBuffer;
public class WhiteCloth : MonoBehaviour
{
    SpriteRenderer sr;
    Coroutine fade;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        sr= gameObject.GetComponent<SpriteRenderer>();
    }

    // Update is called once per frame
    void Update()
    {
        
    }
    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.collider.tag == "RedCloth") {
            print("collided");
            sr.color = Color.red;
        }
    }
   
}
