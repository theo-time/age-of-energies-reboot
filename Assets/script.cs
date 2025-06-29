using UnityEngine;

public class script : MonoBehaviour
{
    private GameObject myGameObject;
    private Transform myTransform;
  // Start is called once before the first execution of Update after the MonoBehaviour is created
  void Start()
  {
    // Get the GameObject and Transform components
      myGameObject = this.gameObject;
      myTransform = this.transform;

  }

  // Update is called once per frame
  void Update()
  {

    myTransform.position += new Vector3(Random.Range(-1f, 1f), Random.Range(-1f, 1f), Random.Range(-1f, 1f));
    myTransform.rotation = Quaternion.Euler(Random.Range(0f, 360f), Random.Range(0f, 360f), Random.Range(0f, 360f));
    myTransform.localScale = new Vector3(Random.Range(0.5f, 2f), Random.Range(0.5f, 2f), Random.Range(0.5f, 2f));
    myGameObject.GetComponent<Renderer>().material.color = new Color(Random.Range(0f, 1f), Random.Range(0f, 1f), Random.Range(0f, 1f));

  }
}
