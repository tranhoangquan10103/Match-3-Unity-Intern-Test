using DG.Tweening;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class BoardController : MonoBehaviour
{
    public event Action OnMoveEvent = delegate { };

    public bool IsBusy { get; private set; }

    private Board m_board;
    private BottomCellArea m_bottomCellArea;

    private GameManager m_gameManager;

    private Camera m_cam;

    private GameSettings m_gameSettings;

    private bool m_gameOver;
    private bool m_isAutoplayActive;
    private bool m_autoplayGoalWin;
    private bool m_isTimeAttackMode;
    private Dictionary<Item, Cell> m_itemOriginalPositions = new Dictionary<Item, Cell>();

    public void StartGame(GameManager gameManager, GameSettings gameSettings, bool isTimeAttack = false)
    {
        m_gameManager = gameManager;

        m_gameSettings = gameSettings;
        m_isTimeAttackMode = isTimeAttack;

        m_gameManager.StateChangedAction += OnGameStateChange;

        m_cam = Camera.main;

        m_board = new Board(this.transform, gameSettings);
        
        GameObject bottomAreaGO = new GameObject("BottomCellArea");
        bottomAreaGO.transform.SetParent(this.transform);
        m_bottomCellArea = bottomAreaGO.AddComponent<BottomCellArea>();
        m_bottomCellArea.Setup(this.transform, gameSettings);
        m_bottomCellArea.OnThreeMatchCleared += OnThreeMatchCleared;
        m_bottomCellArea.OnAllCellsFilled += OnAllCellsFilled;
        m_bottomCellArea.OnItemCleared += OnItemCleared;
        m_bottomCellArea.OnNotBusy += OnBottomCellAreaNotBusy;

        Fill();
    }

    private void Fill()
    {
        m_board.Fill();
        IsBusy = false;
    }

    private void OnGameStateChange(GameManager.eStateGame state)
    {
        switch (state)
        {
            case GameManager.eStateGame.GAME_STARTED:
                IsBusy = false;
                break;
            case GameManager.eStateGame.PAUSE:
                IsBusy = true;
                break;
            case GameManager.eStateGame.GAME_OVER:
                m_gameOver = true;
                StopAutoplay();
                break;
        }
    }


    public void Update()
    {
        if (m_gameOver) return;
        if (IsBusy && !m_isAutoplayActive) return;

        if (Input.GetMouseButtonDown(0) && !m_isAutoplayActive)
        {
            var hit = Physics2D.Raycast(m_cam.ScreenToWorldPoint(Input.mousePosition), Vector2.zero);
            if (hit.collider != null)
            {
                Cell cell = hit.collider.GetComponent<Cell>();
                if (cell != null && !cell.IsEmpty)
                {
                    if (cell.BoardX >= 0 && cell.BoardY >= 0)
                    {
                        TryMoveItemToBottom(cell);
                    }
                    else if (m_isTimeAttackMode && cell.BoardX < 0)
                    {
                        TryReturnItemToBoard(cell);
                    }
                }
            }
        }
    }
    
    private void TryMoveItemToBottom(Cell cell)
    {
        if (cell.IsEmpty || m_bottomCellArea.IsFull) return;
        
        IsBusy = true;
        Item item = cell.Item;
        cell.Free();
        CheckWinCondition();
        
        if (m_isTimeAttackMode)
        {
            m_itemOriginalPositions[item] = cell;
        }
        
        if (m_bottomCellArea.TryAddItem(item, () =>
        {
            if (!m_gameOver)
            {
                IsBusy = false;
                CheckWinCondition();
            }
        }))
        {
            OnMoveEvent();
        }
        else
        {
            cell.Assign(item);
            if (m_isTimeAttackMode)
            {
                m_itemOriginalPositions.Remove(item);
            }
            IsBusy = false;
        }
    }
    
    private void TryReturnItemToBoard(Cell bottomCell)
    {
        if (bottomCell.IsEmpty) return;
        
        Item item = bottomCell.Item;
        bottomCell.Free();
        
        if (m_itemOriginalPositions.ContainsKey(item))
        {
            Cell originalCell = m_itemOriginalPositions[item];
            if (originalCell.IsEmpty)
            {
                IsBusy = true;
                originalCell.Assign(item);
                m_itemOriginalPositions.Remove(item);
                
                item.View.DOMove(originalCell.transform.position, 0.3f).SetEase(DG.Tweening.Ease.OutQuad).OnComplete(() =>
                {
                    IsBusy = false;
                });
                
                Vector3 originalScale = item.View.localScale;
                item.View.DOScale(originalScale * 1.2f, 0.15f).OnComplete(() =>
                {
                    item.View.DOScale(originalScale, 0.15f);
                });
                
                m_bottomCellArea.ShiftItemsLeft();
            }
            else
            {
                Cell emptyCell = m_board.GetFirstEmptyCell();
                if (emptyCell == null)
                {
                    bottomCell.Assign(item);
                    return;
                }
                
                IsBusy = true;
                emptyCell.Assign(item);
                m_itemOriginalPositions[item] = emptyCell;
                
                item.View.DOMove(emptyCell.transform.position, 0.3f).SetEase(DG.Tweening.Ease.OutQuad).OnComplete(() =>
                {
                    IsBusy = false;
                });
                
                m_bottomCellArea.ShiftItemsLeft();
            }
        }
        else
        {
            Cell emptyCell = m_board.GetFirstEmptyCell();
            if (emptyCell == null)
            {
                bottomCell.Assign(item);
                return;
            }
            
            IsBusy = true;
            emptyCell.Assign(item);
            m_itemOriginalPositions[item] = emptyCell;
            
            item.View.DOMove(emptyCell.transform.position, 0.3f).SetEase(DG.Tweening.Ease.OutQuad).OnComplete(() =>
            {
                IsBusy = false;
            });
            
            m_bottomCellArea.ShiftItemsLeft();
        }
    }
    
    private void OnItemCleared(Item item)
    {
        if (m_isTimeAttackMode && m_itemOriginalPositions.ContainsKey(item))
        {
            m_itemOriginalPositions.Remove(item);
        }
    }
    
    private void OnThreeMatchCleared()
    {
        CheckWinCondition();
    }
    
    private void OnBottomCellAreaNotBusy()
    {
        if (!m_gameOver)
        {
            IsBusy = false;
            CheckWinCondition();
        }
    }
    
    private void OnAllCellsFilled()
    {
        if (m_isTimeAttackMode)
        {
            IsBusy = false;
            return;
        }
        
        m_gameOver = true;
        IsBusy = true;
        StartCoroutine(ResetBusyForGameOver());
        m_gameManager.GameOver(false);
    }
    
    private IEnumerator ResetBusyForGameOver()
    {
        yield return new WaitForSeconds(0.1f);
        IsBusy = false;
    }
    
    private void CheckWinCondition()
    {
        if (m_gameOver) return;
        
        if (m_board.IsEmpty())
        {
            m_gameOver = true;
            IsBusy = true;
            m_gameManager.GameOver(true);
            StartCoroutine(ResetBusyForGameOver());
        }
    }

    internal void Clear()
    {
        if (m_board != null)
        {
            m_board.Clear();
        }
        if (m_bottomCellArea != null)
        {
            m_bottomCellArea.Clear();
        }
    }
    
    public void StartAutoplay(bool goalWin)
    {
        m_isAutoplayActive = true;
        m_autoplayGoalWin = goalWin;
        StartCoroutine(AutoplayCoroutine());
    }
    
    public void StopAutoplay()
    {
        m_isAutoplayActive = false;
    }
    
    private IEnumerator AutoplayCoroutine()
    {
        while (m_isAutoplayActive && !m_gameOver)
        {
            while (IsBusy || (m_bottomCellArea != null && m_bottomCellArea.IsBusy))
            {
                yield return new WaitForSeconds(0.1f);
                if (m_gameOver || !m_isAutoplayActive) break;
            }
            
            if (m_gameOver || !m_isAutoplayActive) break;
            
            yield return new WaitForSeconds(0.5f);
            
            if (m_gameOver || !m_isAutoplayActive) break;
            
            if (IsBusy || (m_bottomCellArea != null && m_bottomCellArea.IsBusy))
            {
                continue;
            }
            
            Cell cellToMove = null;
            
            if (m_autoplayGoalWin)
            {
                cellToMove = FindBestCellForWin();
            }
            else
            {
                cellToMove = FindBestCellForLose();
            }
            
            if (cellToMove != null && !cellToMove.IsEmpty && !IsBusy && (m_bottomCellArea == null || !m_bottomCellArea.IsBusy))
            {
                TryMoveItemToBottom(cellToMove);
            }
            
            yield return new WaitForSeconds(0.1f);
        }
    }
    
    private Cell FindBestCellForWin()
    {
        Dictionary<NormalItem.eNormalType, int> bottomCounts = m_bottomCellArea.GetTypeCounts();
        
        foreach (var kvp in bottomCounts)
        {
            if (kvp.Value == 2)
            {
                List<Cell> cellsWithType = m_board.GetCellsWithType(kvp.Key);
                if (cellsWithType.Count > 0)
                {
                    return cellsWithType[UnityEngine.Random.Range(0, cellsWithType.Count)];
                }
            }
        }
        
        foreach (var kvp in bottomCounts)
        {
            if (kvp.Value == 1)
            {
                List<Cell> cellsWithType = m_board.GetCellsWithType(kvp.Key);
                if (cellsWithType.Count > 0)
                {
                    return cellsWithType[UnityEngine.Random.Range(0, cellsWithType.Count)];
                }
            }
        }
        
        return m_board.GetRandomNonEmptyCell();
    }
    
    private Cell FindBestCellForLose()
    {
        Dictionary<NormalItem.eNormalType, int> bottomCounts = m_bottomCellArea.GetTypeCounts();
        List<Cell> allCells = m_board.GetAllNonEmptyCells();
        
        List<Cell> safeCells = new List<Cell>();
        foreach (var cell in allCells)
        {
            if (cell.Item is NormalItem)
            {
                NormalItem normalItem = cell.Item as NormalItem;
                if (!m_bottomCellArea.WouldCreateMatch(normalItem.ItemType))
                {
                    safeCells.Add(cell);
                }
            }
        }
        
        if (safeCells.Count > 0)
        {
            return safeCells[UnityEngine.Random.Range(0, safeCells.Count)];
        }
        
        return m_board.GetRandomNonEmptyCell();
    }
}
