using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class UIPanelGameOver : MonoBehaviour, IMenu
{
    [SerializeField] private Button btnClose;
    
    [SerializeField] private Text txtResult;

    private UIMainManager m_mngr;

    private void Awake()
    {
        if (btnClose) btnClose.onClick.AddListener(OnClickClose);
    }

    private void OnDestroy()
    {
        if (btnClose) btnClose.onClick.RemoveAllListeners();
    }

    private void OnClickClose()
    {
        m_mngr.ShowMainMenu();
    }

    public void Hide()
    {
        this.gameObject.SetActive(false);
    }

    public void Setup(UIMainManager mngr)
    {
        m_mngr = mngr;
    }

    public void Show()
    {
        this.gameObject.SetActive(true);
        
        // Update result text - use a small delay to ensure GameManager has updated the win state
        StartCoroutine(UpdateResultText());
    }
    
    private IEnumerator UpdateResultText()
    {
        // Wait a frame to ensure GameManager state is updated
        yield return null;
        
        if (txtResult != null && m_mngr != null)
        {
            bool isWin = m_mngr.IsGameWin();
            txtResult.text = isWin ? "You Win!" : "You Lose!";
        }
    }

}
