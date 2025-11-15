using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class UIPanelMain : MonoBehaviour, IMenu
{
    [SerializeField] private Button btnTimer;

    [SerializeField] private Button btnMoves;
    
    [SerializeField] private Button btnAutoplay;
    
    [SerializeField] private Button btnAutoLose;
    
    [SerializeField] private Button btnTimeAttack;

    private UIMainManager m_mngr;

    private void Awake()
    {
        if (btnMoves) btnMoves.onClick.AddListener(OnClickMoves);
        if (btnTimer) btnTimer.onClick.AddListener(OnClickTimer);
        if (btnAutoplay) btnAutoplay.onClick.AddListener(OnClickAutoplay);
        if (btnAutoLose) btnAutoLose.onClick.AddListener(OnClickAutoLose);
        if (btnTimeAttack) btnTimeAttack.onClick.AddListener(OnClickTimeAttack);
    }

    private void OnDestroy()
    {
        if (btnMoves) btnMoves.onClick.RemoveAllListeners();
        if (btnTimer) btnTimer.onClick.RemoveAllListeners();
        if (btnAutoplay) btnAutoplay.onClick.RemoveAllListeners();
        if (btnAutoLose) btnAutoLose.onClick.RemoveAllListeners();
        if (btnTimeAttack) btnTimeAttack.onClick.RemoveAllListeners();
    }

    public void Setup(UIMainManager mngr)
    {
        m_mngr = mngr;
    }

    private void OnClickTimer()
    {
        m_mngr.LoadLevelTimer();
    }

    private void OnClickMoves()
    {
        m_mngr.LoadLevelMoves();
    }
    
    private void OnClickAutoplay()
    {
        m_mngr.StartAutoplay(true);
    }
    
    private void OnClickAutoLose()
    {
        m_mngr.StartAutoplay(false);
    }
    
    private void OnClickTimeAttack()
    {
        m_mngr.LoadLevelTimeAttack();
    }

    public void Show()
    {
        this.gameObject.SetActive(true);
        
        StartCoroutine(ShowAutoplayButtons());
    }

    private IEnumerator ShowAutoplayButtons()
    {
        yield return null;
        
        if (btnAutoplay) btnAutoplay.gameObject.SetActive(true);
        if (btnAutoLose) btnAutoLose.gameObject.SetActive(true);
        
        UIPanelGame gamePanel = FindObjectOfType<UIPanelGame>();
        if (gamePanel != null)
        {
            GameObject autoplayBtn = GameObject.Find("ButtonAutoplay");
            GameObject autoLoseBtn = GameObject.Find("ButtonAutoLose");
            
            if (autoplayBtn != null) autoplayBtn.SetActive(true);
            if (autoLoseBtn != null) autoLoseBtn.SetActive(true);
        }
    }

    private void OnEnable()
    {
        if (btnAutoplay) btnAutoplay.gameObject.SetActive(true);
        if (btnAutoLose) btnAutoLose.gameObject.SetActive(true);
    }

    public void Hide()
    {
        this.gameObject.SetActive(false);
    }
}
