using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using DG.Tweening;

public class BottomCellArea : MonoBehaviour
{
    private const int BOTTOM_CELL_COUNT = 5;
    
    private Cell[] m_bottomCells;
    private Transform m_root;
    private GameSettings m_gameSettings;
    
    public event Action OnThreeMatchCleared = delegate { };
    public event Action OnAllCellsFilled = delegate { };
    public event Action<Item> OnItemCleared = delegate { };
    public event Action OnNotBusy = delegate { };
    
    public int EmptyCellCount
    {
        get
        {
            return m_bottomCells.Count(cell => cell.IsEmpty);
        }
    }
    
    public bool IsFull
    {
        get
        {
            return EmptyCellCount == 0;
        }
    }
    
    public void Setup(Transform root, GameSettings gameSettings)
    {
        m_root = root;
        m_gameSettings = gameSettings;
        m_bottomCells = new Cell[BOTTOM_CELL_COUNT];
        
        CreateBottomCells();
    }
    
    private void CreateBottomCells()
    {
        GameObject prefabBG = Resources.Load<GameObject>(Constants.PREFAB_CELL_BACKGROUND);
        Vector3 origin = new Vector3(-BOTTOM_CELL_COUNT * 0.5f + 0.5f, -m_gameSettings.BoardSizeY * 0.5f - 1.5f, 0f);
        
        for (int i = 0; i < BOTTOM_CELL_COUNT; i++)
        {
            GameObject go = GameObject.Instantiate(prefabBG);
            go.transform.position = origin + new Vector3(i, 0f, 0f);
            go.transform.SetParent(m_root);
            
            Cell cell = go.GetComponent<Cell>();
            cell.Setup(-1, -1 - i);
            
            m_bottomCells[i] = cell;
        }
    }
    
    private System.Action m_onItemAddedCallback;
    private bool m_isBusy = false;
    
    public bool IsBusy
    {
        get { return m_isBusy; }
    }
    
    public bool TryAddItem(Item item, System.Action onAnimationComplete = null)
    {
        if (m_isBusy)
        {
            return false;
        }
        
        NormalItem normalItem = item as NormalItem;
        if (normalItem == null)
        {
            return TryAddItemToFirstEmpty(item, onAnimationComplete);
        }
        
        int targetIndex = -1;
        
        List<int> sameTypeIndices = new List<int>();
        for (int i = 0; i < m_bottomCells.Length; i++)
        {
            if (!m_bottomCells[i].IsEmpty && m_bottomCells[i].Item is NormalItem)
            {
                NormalItem existingItem = m_bottomCells[i].Item as NormalItem;
                if (existingItem.ItemType == normalItem.ItemType)
                {
                    sameTypeIndices.Add(i);
                }
            }
        }
        
        if (sameTypeIndices.Count > 0)
        {
            foreach (int sameTypeIndex in sameTypeIndices)
            {
                int rightIndex = sameTypeIndex + 1;
                if (rightIndex < m_bottomCells.Length)
                {
                    if (m_bottomCells[rightIndex].IsEmpty)
                    {
                        targetIndex = rightIndex;
                        break;
                    }
                    else if (m_bottomCells[rightIndex].Item is NormalItem)
                    {
                        NormalItem rightItem = m_bottomCells[rightIndex].Item as NormalItem;
                        if (rightItem.ItemType != normalItem.ItemType && CanShiftRight(rightIndex))
                        {
                            targetIndex = rightIndex;
                            break;
                        }
                    }
                }
                int leftIndex = sameTypeIndex - 1;
                if (leftIndex >= 0 && m_bottomCells[leftIndex].IsEmpty)
                {
                    targetIndex = leftIndex;
                    break;
                }
            }
        }
        
        if (targetIndex == -1)
        {
            for (int i = 0; i < m_bottomCells.Length; i++)
            {
                if (m_bottomCells[i].IsEmpty)
                {
                    targetIndex = i;
                    break;
                }
            }
        }
        
        if (targetIndex == -1)
        {
            return false;
        }
        
        if (targetIndex >= 0 && targetIndex < m_bottomCells.Length && !m_bottomCells[targetIndex].IsEmpty)
        {
            ShiftItemsRight(targetIndex);
        }
        
        m_isBusy = true;
        m_bottomCells[targetIndex].Assign(item);
        m_onItemAddedCallback = onAnimationComplete;
        
        Vector3 targetPos = m_bottomCells[targetIndex].transform.position;
        item.View.DOMove(targetPos, 0.3f).SetEase(DG.Tweening.Ease.OutQuad);
        
        Vector3 originalScale = item.View.localScale;
        item.View.DOScale(originalScale * 1.2f, 0.15f).OnComplete(() =>
        {
            item.View.DOScale(originalScale, 0.15f).OnComplete(() =>
            {
                CheckForMatches();
            });
        });
        
        return true;
    }
    
    private bool TryAddItemToFirstEmpty(Item item, System.Action onAnimationComplete = null)
    {
        for (int i = 0; i < m_bottomCells.Length; i++)
        {
            if (m_bottomCells[i].IsEmpty)
            {
                m_isBusy = true;
                m_bottomCells[i].Assign(item);
                m_onItemAddedCallback = onAnimationComplete;
                
                Vector3 targetPos = m_bottomCells[i].transform.position;
                item.View.DOMove(targetPos, 0.3f).SetEase(DG.Tweening.Ease.OutQuad);
                
                Vector3 originalScale = item.View.localScale;
                item.View.DOScale(originalScale * 1.2f, 0.15f).OnComplete(() =>
                {
                    item.View.DOScale(originalScale, 0.15f).OnComplete(() =>
                    {
                        CheckForMatches();
                    });
                });
                
                return true;
            }
        }
        return false;
    }
    
    private void CheckForMatches()
    {
        Dictionary<NormalItem.eNormalType, List<Cell>> typeGroups = new Dictionary<NormalItem.eNormalType, List<Cell>>();
        
        foreach (var cell in m_bottomCells)
        {
            if (!cell.IsEmpty && cell.Item is NormalItem)
            {
                NormalItem normalItem = cell.Item as NormalItem;
                if (!typeGroups.ContainsKey(normalItem.ItemType))
                {
                    typeGroups[normalItem.ItemType] = new List<Cell>();
                }
                typeGroups[normalItem.ItemType].Add(cell);
            }
        }
        
        bool foundMatch = false;
        foreach (var kvp in typeGroups)
        {
            if (kvp.Value.Count == 3)
            {
                foreach (var cell in kvp.Value)
                {
                    if (OnItemCleared != null)
                    {
                        OnItemCleared(cell.Item);
                    }
                    cell.ExplodeItem();
                }
                foundMatch = true;
                break;
            }
        }
        
        if (foundMatch)
        {
            OnThreeMatchCleared();
            StartCoroutine(CheckForMatchesDelayed());
        }
        else
        {
            if (IsFull)
            {
                m_onItemAddedCallback = null;
                m_isBusy = false;
                OnNotBusy();
                OnAllCellsFilled();
            }
            else
            {
                m_isBusy = false;
                OnNotBusy();
                if (m_onItemAddedCallback != null)
                {
                    m_onItemAddedCallback();
                    m_onItemAddedCallback = null;
                }
            }
        }
    }
    
    private IEnumerator CheckForMatchesDelayed()
    {
        yield return new WaitForSeconds(0.4f);
        ShiftItemsLeft();
        CheckForMatches();
    }
    
    private bool CanShiftRight(int insertIndex)
    {
        if (IsFull)
        {
            return false;
        }
        
        for (int i = insertIndex; i < m_bottomCells.Length; i++)
        {
            if (m_bottomCells[i].IsEmpty)
            {
                return true;
            }
        }
        return false;
    }
    
    private void ShiftItemsRight(int insertIndex)
    {
        int rightmostEmptyIndex = -1;
        for (int i = m_bottomCells.Length - 1; i >= insertIndex; i--)
        {
            if (m_bottomCells[i].IsEmpty)
            {
                rightmostEmptyIndex = i;
                break;
            }
        }
        
        for (int i = rightmostEmptyIndex; i > insertIndex; i--)
        {
            int sourceIndex = i - 1;
            if (!m_bottomCells[sourceIndex].IsEmpty)
            {
                Item item = m_bottomCells[sourceIndex].Item;
                m_bottomCells[sourceIndex].Free();
                m_bottomCells[i].Assign(item);
                
                Vector3 targetPos = m_bottomCells[i].transform.position;
                item.View.DOMove(targetPos, 0.2f).SetEase(DG.Tweening.Ease.OutQuad);
            }
        }
    }
    
    public void ShiftItemsLeft()
    {
        int writeIndex = 0;
        for (int readIndex = 0; readIndex < m_bottomCells.Length; readIndex++)
        {
            if (!m_bottomCells[readIndex].IsEmpty)
            {
                if (readIndex != writeIndex)
                {
                    Item item = m_bottomCells[readIndex].Item;
                    m_bottomCells[readIndex].Free();
                    m_bottomCells[writeIndex].Assign(item);
                    
                    Vector3 targetPos = m_bottomCells[writeIndex].transform.position;
                    item.View.DOMove(targetPos, 0.2f).SetEase(DG.Tweening.Ease.OutQuad);
                }
                writeIndex++;
            }
        }
    }
    
    public void Clear()
    {
        if (m_bottomCells != null)
        {
            foreach (var cell in m_bottomCells)
            {
                if (cell != null)
                {
                    cell.Clear();
                    GameObject.Destroy(cell.gameObject);
                }
            }
            m_bottomCells = null;
        }
    }
    
    public Cell GetFirstEmptyCell()
    {
        foreach (var cell in m_bottomCells)
        {
            if (cell.IsEmpty)
            {
                return cell;
            }
        }
        return null;
    }
    
    public List<Cell> GetAllCells()
    {
        return new List<Cell>(m_bottomCells);
    }
    
    public Dictionary<NormalItem.eNormalType, int> GetTypeCounts()
    {
        Dictionary<NormalItem.eNormalType, int> counts = new Dictionary<NormalItem.eNormalType, int>();
        
        foreach (var cell in m_bottomCells)
        {
            if (!cell.IsEmpty && cell.Item is NormalItem)
            {
                NormalItem normalItem = cell.Item as NormalItem;
                if (!counts.ContainsKey(normalItem.ItemType))
                {
                    counts[normalItem.ItemType] = 0;
                }
                counts[normalItem.ItemType]++;
            }
        }
        
        return counts;
    }
    
    public bool WouldCreateMatch(NormalItem.eNormalType itemType)
    {
        Dictionary<NormalItem.eNormalType, int> counts = GetTypeCounts();
        if (counts.ContainsKey(itemType))
        {
            return counts[itemType] == 2;
        }
        return false;
    }
}

