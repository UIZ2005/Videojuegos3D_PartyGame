using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class PlayerWin : MonoBehaviour
{
    public GameObject canvaswin;
    private movePlayer[] players;
    public GameObject[] skins;
    private Animator anim;
    private AudioSource audioSource;
    public AudioClip audioClip;
    public GameObject[] Cameras;
    void Start()
    {
        audioSource = GetComponent<AudioSource>();
    }

    // Update is called once per frame
    private void OnTriggerEnter(Collider other)
    {
        players = FindObjectsByType<movePlayer>(FindObjectsSortMode.None);
        if (other.CompareTag("Player"))
        {
            Cameras[0].SetActive(true);
            Cameras[1].SetActive(false);
            if (other.GetComponent<movePlayer>().condiamante)
            {
                skins[other.GetComponent<movePlayer>().numplayer].SetActive(true);
                anim = skins[other.GetComponent<movePlayer>().numplayer].GetComponent<Animator>();

                Debug.Log(skins[other.GetComponent<movePlayer>().numplayer]);
                Debug.Log(anim);

                foreach (movePlayer player in players)
                {
                    Debug.Log("se elimino un jugador");
                    player.gameObject.SetActive(false);
                }
                
                Cursor.lockState = CursorLockMode.None;
                StartCoroutine(empiezaVictoria());
                
            }
        }
    }

    IEnumerator empiezaVictoria()
    {
        Debug.Log("corrutina?");
        audioSource.PlayOneShot(audioClip);
        anim.SetTrigger("win");
        yield return new WaitForSeconds(7f);
        canvaswin.SetActive(true);
        yield return new WaitForSeconds(3f);
        
        SceneManager.LoadScene("MenuInteractivoInicio");

        yield return null;
    }
}
