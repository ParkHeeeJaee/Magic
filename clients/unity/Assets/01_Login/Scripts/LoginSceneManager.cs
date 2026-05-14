using UnityEngine;

public class LoginSceneManager : MonoBehaviour
{
    public GameObject loginPanel;
    public GameObject signupPanel;



    public void ShowLoginPanel()
    {
        loginPanel.SetActive(true);
        signupPanel.SetActive(false);
    }

    public void ShowSignupPanel()
    {
        loginPanel.SetActive(false);
        signupPanel.SetActive(true);
    }
}