using UnityEngine;

public class MenuCameraMover : MonoBehaviour
{
    public Transform cameraTransform;
    public Transform mainMenuTarget;
    public Transform settingsTarget;
    public GameObject mainMenuPanel;
    public GameObject settingsPanel;
    public float moveSpeed = 4f;

    private Transform currentTarget;
    private GameObject panelToShowAfterMove;

    void Start()
    {
        currentTarget = mainMenuTarget;
        if (cameraTransform != null && mainMenuTarget != null)
        {
            cameraTransform.position = mainMenuTarget.position;
            cameraTransform.rotation = mainMenuTarget.rotation;
        }
        ShowOnlyPanel(mainMenuPanel);
    }

    void Update()
    {
        if (cameraTransform == null || currentTarget == null) return;

        cameraTransform.position = Vector3.Lerp(
            cameraTransform.position,
            currentTarget.position,
            Time.deltaTime * moveSpeed
        );

        cameraTransform.rotation = Quaternion.Slerp(
            cameraTransform.rotation,
            currentTarget.rotation,
            Time.deltaTime * moveSpeed
        );

        if (panelToShowAfterMove != null &&
            Vector3.Distance(cameraTransform.position, currentTarget.position) < 0.05f)
        {
            ShowOnlyPanel(panelToShowAfterMove);
            panelToShowAfterMove = null;
        }
    }

    public void GoToSettings()
    {
        HideAllPanels();
        currentTarget = settingsTarget;
        panelToShowAfterMove = settingsPanel;
    }

    public void GoToMainMenu()
    {
        HideAllPanels();
        currentTarget = mainMenuTarget;
        panelToShowAfterMove = mainMenuPanel;
    }

    private void HideAllPanels()
    {
        if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(false);
    }

    private void ShowOnlyPanel(GameObject activePanel)
    {
        HideAllPanels();
        if (activePanel != null) activePanel.SetActive(true);
    }
}
