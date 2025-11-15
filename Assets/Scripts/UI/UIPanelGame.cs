using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class UIPanelGame : MonoBehaviour,IMenu
{
    public Text LevelConditionView;

    [SerializeField] private Button btnPause;
    
    [SerializeField] private Button btnAutoplay;
    
    [SerializeField] private Button btnAutoLose;

    private UIMainManager m_mngr;

    private void Awake()
    {
        if (btnPause) btnPause.onClick.AddListener(OnClickPause);
        if (btnAutoplay) btnAutoplay.onClick.AddListener(OnClickAutoplay);
        if (btnAutoLose) btnAutoLose.onClick.AddListener(OnClickAutoLose);
    }

    private void OnDestroy()
    {
        if (btnPause) btnPause.onClick.RemoveAllListeners();
        if (btnAutoplay) btnAutoplay.onClick.RemoveAllListeners();
        if (btnAutoLose) btnAutoLose.onClick.RemoveAllListeners();
    }

    private void OnClickPause()
    {
        m_mngr.ShowPauseMenu();
    }
    
    private void OnClickAutoplay()
    {
        m_mngr.StartAutoplay(true); // true = win goal
    }
    
    private void OnClickAutoLose()
    {
        m_mngr.StartAutoplay(false); // false = lose goal
    }

    public void Setup(UIMainManager mngr)
    {
        m_mngr = mngr;
    }

    public void Show()
    {
        this.gameObject.SetActive(true);
        
        // Hide autoplay buttons in Time Attack mode
        if (m_mngr != null && m_mngr.IsTimeAttackMode())
        {
            if (btnAutoplay) btnAutoplay.gameObject.SetActive(false);
            if (btnAutoLose) btnAutoLose.gameObject.SetActive(false);
        }
        else
        {
            if (btnAutoplay) btnAutoplay.gameObject.SetActive(true);
            if (btnAutoLose) btnAutoLose.gameObject.SetActive(true);
        }
    }

    public void Hide()
    {
        this.gameObject.SetActive(false);
    }
}
