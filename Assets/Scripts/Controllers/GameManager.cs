using DG.Tweening;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class GameManager : MonoBehaviour
{
    public event Action<eStateGame> StateChangedAction = delegate { };

    public enum eLevelMode
    {
        TIMER,
        MOVES,
        TIME_ATTACK
    }

    public enum eStateGame
    {
        SETUP,
        MAIN_MENU,
        GAME_STARTED,
        PAUSE,
        GAME_OVER,
    }

    private eStateGame m_state;
    public eStateGame State
    {
        get { return m_state; }
        private set
        {
            m_state = value;
            StateChangedAction(m_state);
        }
    }


    private GameSettings m_gameSettings;


    private BoardController m_boardController;

    private UIMainManager m_uiMenu;

    private LevelCondition m_levelCondition;

    private void Awake()
    {
        State = eStateGame.SETUP;

        m_gameSettings = Resources.Load<GameSettings>(Constants.GAME_SETTINGS_PATH);

        m_uiMenu = FindObjectOfType<UIMainManager>();
        m_uiMenu.Setup(this);
    }

    void Start()
    {
        State = eStateGame.MAIN_MENU;
    }

    void Update()
    {
        if (m_boardController != null) m_boardController.Update();
    }


    internal void SetState(eStateGame state)
    {
        State = state;

        if(State == eStateGame.PAUSE)
        {
            DOTween.PauseAll();
        }
        else
        {
            DOTween.PlayAll();
        }
    }

    public void LoadLevel(eLevelMode mode)
    {
        m_isWin = false;
        m_currentMode = mode;
        
        m_boardController = new GameObject("BoardController").AddComponent<BoardController>();
        bool isTimeAttack = (mode == eLevelMode.TIME_ATTACK);
        m_boardController.StartGame(this, m_gameSettings, isTimeAttack);

        State = eStateGame.GAME_STARTED;
        
        if (mode == eLevelMode.TIME_ATTACK)
        {
            if (m_timeAttackTimerCoroutine != null)
            {
                StopCoroutine(m_timeAttackTimerCoroutine);
            }
            m_timeAttackTimerCoroutine = StartCoroutine(TimeAttackTimer());
        }
    }
    
    private Coroutine m_timeAttackTimerCoroutine;
    
    private IEnumerator TimeAttackTimer()
    {
        float timeLeft = 60f;
        UpdateTimerDisplay((int)timeLeft);
        yield return null;
        
        while (timeLeft > 0)
        {
            yield return new WaitForSecondsRealtime(1f);
            
            if (m_boardController == null || State != eStateGame.GAME_STARTED)
            {
                yield break;
            }
            
            timeLeft -= 1f;
            UpdateTimerDisplay((int)timeLeft);
        }
        
        if (m_boardController != null && State == eStateGame.GAME_STARTED)
        {
            m_boardController.StopAutoplay();
            GameOver(false);
        }
    }
    
    private void UpdateTimerDisplay(int seconds)
    {
        if (m_uiMenu != null)
        {
            Text timerView = m_uiMenu.GetLevelConditionView();
            if (timerView != null)
            {
                timerView.text = $"Time: {seconds}s";
            }
        }
    }
    
    public bool IsTimeAttackMode()
    {
        return m_currentMode == eLevelMode.TIME_ATTACK;
    }
    
    private eLevelMode m_currentMode;
    
    public void StartAutoplay(bool goalWin)
    {
        if (m_boardController == null)
        {
            LoadLevel(eLevelMode.MOVES);
        }
        
        if (m_boardController != null)
        {
            m_boardController.StartAutoplay(goalWin);
        }
    }

    public void GameOver(bool isWin)
    {
        StartCoroutine(WaitBoardController(isWin));
    }
    
    public void GameOver()
    {
        GameOver(false);
    }

    internal void ClearLevel()
    {
        if (m_boardController)
        {
            m_boardController.Clear();
            Destroy(m_boardController.gameObject);
            m_boardController = null;
        }
    }

    private bool m_isWin = false;
    
    private IEnumerator WaitBoardController(bool isWin)
    {
        m_isWin = isWin;
        
        while (m_boardController != null && m_boardController.IsBusy)
        {
            yield return new WaitForEndOfFrame();
        }

        yield return new WaitForSeconds(1f);
        State = eStateGame.GAME_OVER;

        if (m_levelCondition != null)
        {
            m_levelCondition.ConditionCompleteEvent -= GameOver;

            Destroy(m_levelCondition);
            m_levelCondition = null;
        }
    }
    
    public bool IsWin()
    {
        return m_isWin;
    }
}
