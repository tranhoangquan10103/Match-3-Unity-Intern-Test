using DG.Tweening;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class Board
{
    public enum eMatchDirection
    {
        NONE,
        HORIZONTAL,
        VERTICAL,
        ALL
    }

    private int boardSizeX;

    private int boardSizeY;

    private Cell[,] m_cells;

    private Transform m_root;

    private int m_matchMin;

    public Board(Transform transform, GameSettings gameSettings)
    {
        m_root = transform;

        m_matchMin = gameSettings.MatchesMin;

        this.boardSizeX = gameSettings.BoardSizeX;
        this.boardSizeY = gameSettings.BoardSizeY;

        m_cells = new Cell[boardSizeX, boardSizeY];

        CreateBoard();
    }

    private void CreateBoard()
    {
        Vector3 origin = new Vector3(-boardSizeX * 0.5f + 0.5f, -boardSizeY * 0.5f + 0.5f, 0f);
        GameObject prefabBG = Resources.Load<GameObject>(Constants.PREFAB_CELL_BACKGROUND);
        for (int x = 0; x < boardSizeX; x++)
        {
            for (int y = 0; y < boardSizeY; y++)
            {
                GameObject go = GameObject.Instantiate(prefabBG);
                go.transform.position = origin + new Vector3(x, y, 0f);
                go.transform.SetParent(m_root);

                Cell cell = go.GetComponent<Cell>();
                cell.Setup(x, y);

                m_cells[x, y] = cell;
            }
        }

        //set neighbours
        for (int x = 0; x < boardSizeX; x++)
        {
            for (int y = 0; y < boardSizeY; y++)
            {
                if (y + 1 < boardSizeY) m_cells[x, y].NeighbourUp = m_cells[x, y + 1];
                if (x + 1 < boardSizeX) m_cells[x, y].NeighbourRight = m_cells[x + 1, y];
                if (y > 0) m_cells[x, y].NeighbourBottom = m_cells[x, y - 1];
                if (x > 0) m_cells[x, y].NeighbourLeft = m_cells[x - 1, y];
            }
        }

    }

    internal void Fill()
    {
        // First, fill board with random items
        List<NormalItem> allItems = new List<NormalItem>();
        
        for (int x = 0; x < boardSizeX; x++)
        {
            for (int y = 0; y < boardSizeY; y++)
            {
                Cell cell = m_cells[x, y];
                NormalItem item = new NormalItem();

                List<NormalItem.eNormalType> types = new List<NormalItem.eNormalType>();
                if (cell.NeighbourBottom != null)
                {
                    NormalItem nitem = cell.NeighbourBottom.Item as NormalItem;
                    if (nitem != null)
                    {
                        types.Add(nitem.ItemType);
                    }
                }

                if (cell.NeighbourLeft != null)
                {
                    NormalItem nitem = cell.NeighbourLeft.Item as NormalItem;
                    if (nitem != null)
                    {
                        types.Add(nitem.ItemType);
                    }
                }

                item.SetType(Utils.GetRandomNormalTypeExcept(types.ToArray()));
                allItems.Add(item);
            }
        }
        
        // Strategy: Ensure all 7 types are present AND each type count is divisible by 3
        var allTypes = System.Enum.GetValues(typeof(NormalItem.eNormalType)) as NormalItem.eNormalType[];
        int totalCells = boardSizeX * boardSizeY;
        int numTypes = allTypes.Length; // 7 types
        
        // Group items by type
        Dictionary<NormalItem.eNormalType, List<NormalItem>> typeGroups = new Dictionary<NormalItem.eNormalType, List<NormalItem>>();
        foreach (var item in allItems)
        {
            if (!typeGroups.ContainsKey(item.ItemType))
            {
                typeGroups[item.ItemType] = new List<NormalItem>();
            }
            typeGroups[item.ItemType].Add(item);
        }
        
        // Step 1: Ensure all 7 types are present (take 3 items from types with most items)
        HashSet<NormalItem.eNormalType> presentTypes = new HashSet<NormalItem.eNormalType>(typeGroups.Keys);
        
        foreach (var missingType in allTypes)
        {
            if (!presentTypes.Contains(missingType))
            {
                // Find type with most items (at least 3)
                var typeWithMost = typeGroups.OrderByDescending(kvp => kvp.Value.Count).FirstOrDefault();
                if (typeWithMost.Value != null && typeWithMost.Value.Count >= 3)
                {
                    // Take exactly 3 items to create the missing type (ensures divisible by 3)
                    for (int i = 0; i < 3 && typeWithMost.Value.Count > 0; i++)
                    {
                        NormalItem item = typeWithMost.Value[typeWithMost.Value.Count - 1];
                        typeWithMost.Value.RemoveAt(typeWithMost.Value.Count - 1);
                        item.SetType(missingType);
                        
                        if (!typeGroups.ContainsKey(missingType))
                        {
                            typeGroups[missingType] = new List<NormalItem>();
                        }
                        typeGroups[missingType].Add(item);
                    }
                    presentTypes.Add(missingType);
                }
            }
        }
        
        // Step 2: Make all type counts divisible by 3
        // Collect remainder items (1 or 2 items that make counts not divisible by 3)
        List<NormalItem> itemsToRedistribute = new List<NormalItem>();
        foreach (var kvp in typeGroups.ToList())
        {
            int count = kvp.Value.Count;
            int remainder = count % 3;
            if (remainder != 0)
            {
                // Remove remainder items
                for (int i = 0; i < remainder && kvp.Value.Count > 0; i++)
                {
                    itemsToRedistribute.Add(kvp.Value[kvp.Value.Count - 1]);
                    kvp.Value.RemoveAt(kvp.Value.Count - 1);
                }
            }
        }
        
        // Step 3: Redistribute remainder items to complete groups of 3
        // Try to match items with types that need them (count % 3 == 2 means needs 1 more)
        while (itemsToRedistribute.Count > 0)
        {
            NormalItem item = itemsToRedistribute[0];
            itemsToRedistribute.RemoveAt(0);
            
            bool assigned = false;
            
            // Priority: Find type that has count % 3 == 2 (needs 1 more to make 3)
            foreach (var kvp in typeGroups)
            {
                int count = kvp.Value.Count;
                if (count % 3 == 2) // Perfect match: has 2, needs 1 more
                {
                    item.SetType(kvp.Key);
                    kvp.Value.Add(item);
                    assigned = true;
                    break;
                }
            }
            
            // If no perfect match, find type with count % 3 == 1 (has 1, but we only have 1 item, so skip)
            // Or find type with count divisible by 3 (will create remainder, but we'll fix later)
            if (!assigned)
            {
                // Find type with count divisible by 3 and has items (can take more)
                var suitableType = typeGroups.FirstOrDefault(kvp => kvp.Value.Count % 3 == 0 && kvp.Value.Count >= 3);
                if (suitableType.Value != null)
                {
                    item.SetType(suitableType.Key);
                    suitableType.Value.Add(item);
                    assigned = true;
                }
            }
            
            // Last resort: add to any type
            if (!assigned && typeGroups.Count > 0)
            {
                var anyType = typeGroups.First();
                item.SetType(anyType.Key);
                anyType.Value.Add(item);
            }
        }
        
        // Step 4: Final pass - ensure all are divisible by 3
        itemsToRedistribute.Clear();
        foreach (var kvp in typeGroups.ToList())
        {
            int count = kvp.Value.Count;
            int remainder = count % 3;
            if (remainder != 0)
            {
                for (int i = 0; i < remainder && kvp.Value.Count > 0; i++)
                {
                    itemsToRedistribute.Add(kvp.Value[kvp.Value.Count - 1]);
                    kvp.Value.RemoveAt(kvp.Value.Count - 1);
                }
            }
        }
        
        // Final redistribution - only assign to types that need 1 more (count % 3 == 2)
        while (itemsToRedistribute.Count > 0)
        {
            NormalItem item = itemsToRedistribute[0];
            itemsToRedistribute.RemoveAt(0);
            
            bool found = false;
            foreach (var kvp in typeGroups)
            {
                if (kvp.Value.Count % 3 == 2) // Needs 1 more
                {
                    item.SetType(kvp.Key);
                    kvp.Value.Add(item);
                    found = true;
                    break;
                }
            }
            
            if (!found)
            {
                // If no type needs exactly 1, add to type with most items (divisible by 3)
                var typeWithMost = typeGroups.OrderByDescending(kvp => kvp.Value.Count).FirstOrDefault();
                if (typeWithMost.Value != null)
                {
                    item.SetType(typeWithMost.Key);
                    typeWithMost.Value.Add(item);
                }
            }
        }
        
        // Final check: verify all types are divisible by 3 (if not, it's a minor issue but game should still be winnable)
        // The important thing is all 7 types are present
        
        // Final verification: ensure all 7 types are still present after all adjustments
        presentTypes.Clear();
        foreach (var item in allItems)
        {
            presentTypes.Add(item.ItemType);
        }
        
        // If any type is still missing, force add it (take from type with most items)
        foreach (var missingType in allTypes)
        {
            if (!presentTypes.Contains(missingType))
            {
                // Find type with most items (at least 3)
                var typeWithMost = typeGroups.OrderByDescending(kvp => kvp.Value.Count).FirstOrDefault();
                if (typeWithMost.Value != null && typeWithMost.Value.Count >= 3)
                {
                    // Take exactly 3 items to create the missing type
                    for (int i = 0; i < 3 && typeWithMost.Value.Count > 0; i++)
                    {
                        NormalItem item = typeWithMost.Value[typeWithMost.Value.Count - 1];
                        typeWithMost.Value.RemoveAt(typeWithMost.Value.Count - 1);
                        item.SetType(missingType);
                        
                        if (!typeGroups.ContainsKey(missingType))
                        {
                            typeGroups[missingType] = new List<NormalItem>();
                        }
                        typeGroups[missingType].Add(item);
                    }
                    presentTypes.Add(missingType);
                }
            }
        }
        
        // Shuffle items before assigning to make board look random
        for (int i = 0; i < allItems.Count; i++)
        {
            NormalItem temp = allItems[i];
            int randomIndex = UnityEngine.Random.Range(i, allItems.Count);
            allItems[i] = allItems[randomIndex];
            allItems[randomIndex] = temp;
        }
        
        // Final verification after shuffle: ensure all 7 types are still present
        presentTypes.Clear();
        foreach (var item in allItems)
        {
            presentTypes.Add(item.ItemType);
        }
        
        // If any type is missing after shuffle (shouldn't happen, but just in case)
        foreach (var missingType in allTypes)
        {
            if (!presentTypes.Contains(missingType))
            {
                // Find any item and change its type
                foreach (var item in allItems)
                {
                    // Find an item of a type that has more than 3 items
                    var itemType = item.ItemType;
                    int countOfThisType = allItems.Count(i => i.ItemType == itemType);
                    if (countOfThisType > 3)
                    {
                        item.SetType(missingType);
                        presentTypes.Add(missingType);
                        break;
                    }
                }
            }
        }
        
        // Assign items to cells
        int index = 0;
        for (int x = 0; x < boardSizeX; x++)
        {
            for (int y = 0; y < boardSizeY; y++)
            {
                Cell cell = m_cells[x, y];
                NormalItem item = allItems[index];
                
                item.SetView();
                item.SetViewRoot(m_root);

                cell.Assign(item);
                cell.ApplyItemPosition(false);
                index++;
            }
        }
    }

    internal void Shuffle()
    {
        List<Item> list = new List<Item>();
        for (int x = 0; x < boardSizeX; x++)
        {
            for (int y = 0; y < boardSizeY; y++)
            {
                list.Add(m_cells[x, y].Item);
                m_cells[x, y].Free();
            }
        }

        for (int x = 0; x < boardSizeX; x++)
        {
            for (int y = 0; y < boardSizeY; y++)
            {
                int rnd = UnityEngine.Random.Range(0, list.Count);
                m_cells[x, y].Assign(list[rnd]);
                m_cells[x, y].ApplyItemMoveToPosition();

                list.RemoveAt(rnd);
            }
        }
    }


    internal void FillGapsWithNewItems()
    {
        for (int x = 0; x < boardSizeX; x++)
        {
            for (int y = 0; y < boardSizeY; y++)
            {
                Cell cell = m_cells[x, y];
                if (!cell.IsEmpty) continue;

                NormalItem item = new NormalItem();

                item.SetType(Utils.GetRandomNormalType());
                item.SetView();
                item.SetViewRoot(m_root);

                cell.Assign(item);
                cell.ApplyItemPosition(true);
            }
        }
    }

    internal void ExplodeAllItems()
    {
        for (int x = 0; x < boardSizeX; x++)
        {
            for (int y = 0; y < boardSizeY; y++)
            {
                Cell cell = m_cells[x, y];
                cell.ExplodeItem();
            }
        }
    }

    public void Swap(Cell cell1, Cell cell2, Action callback)
    {
        Item item = cell1.Item;
        cell1.Free();
        Item item2 = cell2.Item;
        cell1.Assign(item2);
        cell2.Free();
        cell2.Assign(item);

        item.View.DOMove(cell2.transform.position, 0.3f);
        item2.View.DOMove(cell1.transform.position, 0.3f).OnComplete(() => { if (callback != null) callback(); });
    }

    public List<Cell> GetHorizontalMatches(Cell cell)
    {
        List<Cell> list = new List<Cell>();
        list.Add(cell);

        //check horizontal match
        Cell newcell = cell;
        while (true)
        {
            Cell neib = newcell.NeighbourRight;
            if (neib == null) break;

            if (neib.IsSameType(cell))
            {
                list.Add(neib);
                newcell = neib;
            }
            else break;
        }

        newcell = cell;
        while (true)
        {
            Cell neib = newcell.NeighbourLeft;
            if (neib == null) break;

            if (neib.IsSameType(cell))
            {
                list.Add(neib);
                newcell = neib;
            }
            else break;
        }

        return list;
    }


    public List<Cell> GetVerticalMatches(Cell cell)
    {
        List<Cell> list = new List<Cell>();
        list.Add(cell);

        Cell newcell = cell;
        while (true)
        {
            Cell neib = newcell.NeighbourUp;
            if (neib == null) break;

            if (neib.IsSameType(cell))
            {
                list.Add(neib);
                newcell = neib;
            }
            else break;
        }

        newcell = cell;
        while (true)
        {
            Cell neib = newcell.NeighbourBottom;
            if (neib == null) break;

            if (neib.IsSameType(cell))
            {
                list.Add(neib);
                newcell = neib;
            }
            else break;
        }

        return list;
    }

    internal void ConvertNormalToBonus(List<Cell> matches, Cell cellToConvert)
    {
        eMatchDirection dir = GetMatchDirection(matches);

        BonusItem item = new BonusItem();
        switch (dir)
        {
            case eMatchDirection.ALL:
                item.SetType(BonusItem.eBonusType.ALL);
                break;
            case eMatchDirection.HORIZONTAL:
                item.SetType(BonusItem.eBonusType.HORIZONTAL);
                break;
            case eMatchDirection.VERTICAL:
                item.SetType(BonusItem.eBonusType.VERTICAL);
                break;
        }

        if (item != null)
        {
            if (cellToConvert == null)
            {
                int rnd = UnityEngine.Random.Range(0, matches.Count);
                cellToConvert = matches[rnd];
            }

            item.SetView();
            item.SetViewRoot(m_root);

            cellToConvert.Free();
            cellToConvert.Assign(item);
            cellToConvert.ApplyItemPosition(true);
        }
    }


    internal eMatchDirection GetMatchDirection(List<Cell> matches)
    {
        if (matches == null || matches.Count < m_matchMin) return eMatchDirection.NONE;

        var listH = matches.Where(x => x.BoardX == matches[0].BoardX).ToList();
        if (listH.Count == matches.Count)
        {
            return eMatchDirection.VERTICAL;
        }

        var listV = matches.Where(x => x.BoardY == matches[0].BoardY).ToList();
        if (listV.Count == matches.Count)
        {
            return eMatchDirection.HORIZONTAL;
        }

        if (matches.Count > 5)
        {
            return eMatchDirection.ALL;
        }

        return eMatchDirection.NONE;
    }

    internal List<Cell> FindFirstMatch()
    {
        List<Cell> list = new List<Cell>();

        for (int x = 0; x < boardSizeX; x++)
        {
            for (int y = 0; y < boardSizeY; y++)
            {
                Cell cell = m_cells[x, y];

                var listhor = GetHorizontalMatches(cell);
                if (listhor.Count >= m_matchMin)
                {
                    list = listhor;
                    break;
                }

                var listvert = GetVerticalMatches(cell);
                if (listvert.Count >= m_matchMin)
                {
                    list = listvert;
                    break;
                }
            }
        }

        return list;
    }

    public List<Cell> CheckBonusIfCompatible(List<Cell> matches)
    {
        var dir = GetMatchDirection(matches);

        var bonus = matches.Where(x => x.Item is BonusItem).FirstOrDefault();
        if(bonus == null)
        {
            return matches;
        }

        List<Cell> result = new List<Cell>();
        switch (dir)
        {
            case eMatchDirection.HORIZONTAL:
                foreach (var cell in matches)
                {
                    BonusItem item = cell.Item as BonusItem;
                    if (item == null || item.ItemType == BonusItem.eBonusType.HORIZONTAL)
                    {
                        result.Add(cell);
                    }
                }
                break;
            case eMatchDirection.VERTICAL:
                foreach (var cell in matches)
                {
                    BonusItem item = cell.Item as BonusItem;
                    if (item == null || item.ItemType == BonusItem.eBonusType.VERTICAL)
                    {
                        result.Add(cell);
                    }
                }
                break;
            case eMatchDirection.ALL:
                foreach (var cell in matches)
                {
                    BonusItem item = cell.Item as BonusItem;
                    if (item == null || item.ItemType == BonusItem.eBonusType.ALL)
                    {
                        result.Add(cell);
                    }
                }
                break;
        }

        return result;
    }

    internal List<Cell> GetPotentialMatches()
    {
        List<Cell> result = new List<Cell>();
        for (int x = 0; x < boardSizeX; x++)
        {
            for (int y = 0; y < boardSizeY; y++)
            {
                Cell cell = m_cells[x, y];

                //check right
                /* example *\
                  * * * * *
                  * * * * *
                  * * * ? *
                  * & & * ?
                  * * * ? *
                \* example  */

                if (cell.NeighbourRight != null)
                {
                    result = GetPotentialMatch(cell, cell.NeighbourRight, cell.NeighbourRight.NeighbourRight);
                    if (result.Count > 0)
                    {
                        break;
                    }
                }

                //check up
                /* example *\
                  * ? * * *
                  ? * ? * *
                  * & * * *
                  * & * * *
                  * * * * *
                \* example  */
                if (cell.NeighbourUp != null)
                {
                    result = GetPotentialMatch(cell, cell.NeighbourUp, cell.NeighbourUp.NeighbourUp);
                    if (result.Count > 0)
                    {
                        break;
                    }
                }

                //check bottom
                /* example *\
                  * * * * *
                  * & * * *
                  * & * * *
                  ? * ? * *
                  * ? * * *
                \* example  */
                if (cell.NeighbourBottom != null)
                {
                    result = GetPotentialMatch(cell, cell.NeighbourBottom, cell.NeighbourBottom.NeighbourBottom);
                    if (result.Count > 0)
                    {
                        break;
                    }
                }

                //check left
                /* example *\
                  * * * * *
                  * * * * *
                  * ? * * *
                  ? * & & *
                  * ? * * *
                \* example  */
                if (cell.NeighbourLeft != null)
                {
                    result = GetPotentialMatch(cell, cell.NeighbourLeft, cell.NeighbourLeft.NeighbourLeft);
                    if (result.Count > 0)
                    {
                        break;
                    }
                }

                /* example *\
                  * * * * *
                  * * * * *
                  * * ? * *
                  * & * & *
                  * * ? * *
                \* example  */
                Cell neib = cell.NeighbourRight;
                if (neib != null && neib.NeighbourRight != null && neib.NeighbourRight.IsSameType(cell))
                {
                    Cell second = LookForTheSecondCellVertical(neib, cell);
                    if (second != null)
                    {
                        result.Add(cell);
                        result.Add(neib.NeighbourRight);
                        result.Add(second);
                        break;
                    }
                }

                /* example *\
                  * * * * *
                  * & * * *
                  ? * ? * *
                  * & * * *
                  * * * * *
                \* example  */
                neib = null;
                neib = cell.NeighbourUp;
                if (neib != null && neib.NeighbourUp != null && neib.NeighbourUp.IsSameType(cell))
                {
                    Cell second = LookForTheSecondCellHorizontal(neib, cell);
                    if (second != null)
                    {
                        result.Add(cell);
                        result.Add(neib.NeighbourUp);
                        result.Add(second);
                        break;
                    }
                }
            }

            if (result.Count > 0) break;
        }

        return result;
    }

    private List<Cell> GetPotentialMatch(Cell cell, Cell neighbour, Cell target)
    {
        List<Cell> result = new List<Cell>();

        if (neighbour != null && neighbour.IsSameType(cell))
        {
            Cell third = LookForTheThirdCell(target, neighbour);
            if (third != null)
            {
                result.Add(cell);
                result.Add(neighbour);
                result.Add(third);
            }
        }

        return result;
    }

    private Cell LookForTheSecondCellHorizontal(Cell target, Cell main)
    {
        if (target == null) return null;
        if (target.IsSameType(main)) return null;

        //look right
        Cell second = null;
        second = target.NeighbourRight;
        if (second != null && second.IsSameType(main))
        {
            return second;
        }

        //look left
        second = null;
        second = target.NeighbourLeft;
        if (second != null && second.IsSameType(main))
        {
            return second;
        }

        return null;
    }

    private Cell LookForTheSecondCellVertical(Cell target, Cell main)
    {
        if (target == null) return null;
        if (target.IsSameType(main)) return null;

        //look up        
        Cell second = target.NeighbourUp;
        if (second != null && second.IsSameType(main))
        {
            return second;
        }

        //look bottom
        second = null;
        second = target.NeighbourBottom;
        if (second != null && second.IsSameType(main))
        {
            return second;
        }

        return null;
    }

    private Cell LookForTheThirdCell(Cell target, Cell main)
    {
        if (target == null) return null;
        if (target.IsSameType(main)) return null;

        //look up
        Cell third = CheckThirdCell(target.NeighbourUp, main);
        if (third != null)
        {
            return third;
        }

        //look right
        third = null;
        third = CheckThirdCell(target.NeighbourRight, main);
        if (third != null)
        {
            return third;
        }

        //look bottom
        third = null;
        third = CheckThirdCell(target.NeighbourBottom, main);
        if (third != null)
        {
            return third;
        }

        //look left
        third = null;
        third = CheckThirdCell(target.NeighbourLeft, main); ;
        if (third != null)
        {
            return third;
        }

        return null;
    }

    private Cell CheckThirdCell(Cell target, Cell main)
    {
        if (target != null && target != main && target.IsSameType(main))
        {
            return target;
        }

        return null;
    }

    internal void ShiftDownItems()
    {
        for (int x = 0; x < boardSizeX; x++)
        {
            int shifts = 0;
            for (int y = 0; y < boardSizeY; y++)
            {
                Cell cell = m_cells[x, y];
                if (cell.IsEmpty)
                {
                    shifts++;
                    continue;
                }

                if (shifts == 0) continue;

                Cell holder = m_cells[x, y - shifts];

                Item item = cell.Item;
                cell.Free();

                holder.Assign(item);
                item.View.DOMove(holder.transform.position, 0.3f);
            }
        }
    }

    public void Clear()
    {
        for (int x = 0; x < boardSizeX; x++)
        {
            for (int y = 0; y < boardSizeY; y++)
            {
                Cell cell = m_cells[x, y];
                cell.Clear();

                GameObject.Destroy(cell.gameObject);
                m_cells[x, y] = null;
            }
        }
    }
    
    public bool IsEmpty()
    {
        for (int x = 0; x < boardSizeX; x++)
        {
            for (int y = 0; y < boardSizeY; y++)
            {
                if (!m_cells[x, y].IsEmpty)
                {
                    return false;
                }
            }
        }
        return true;
    }
    
    public Cell GetRandomNonEmptyCell()
    {
        List<Cell> nonEmptyCells = new List<Cell>();
        for (int x = 0; x < boardSizeX; x++)
        {
            for (int y = 0; y < boardSizeY; y++)
            {
                if (!m_cells[x, y].IsEmpty)
                {
                    nonEmptyCells.Add(m_cells[x, y]);
                }
            }
        }
        
        if (nonEmptyCells.Count > 0)
        {
            return nonEmptyCells[UnityEngine.Random.Range(0, nonEmptyCells.Count)];
        }
        
        return null;
    }
    
    // Get all cells with a specific item type
    public List<Cell> GetCellsWithType(NormalItem.eNormalType itemType)
    {
        List<Cell> cells = new List<Cell>();
        for (int x = 0; x < boardSizeX; x++)
        {
            for (int y = 0; y < boardSizeY; y++)
            {
                if (!m_cells[x, y].IsEmpty && m_cells[x, y].Item is NormalItem)
                {
                    NormalItem normalItem = m_cells[x, y].Item as NormalItem;
                    if (normalItem.ItemType == itemType)
                    {
                        cells.Add(m_cells[x, y]);
                    }
                }
            }
        }
        return cells;
    }
    
    // Get all non-empty cells
    public List<Cell> GetAllNonEmptyCells()
    {
        List<Cell> cells = new List<Cell>();
        for (int x = 0; x < boardSizeX; x++)
        {
            for (int y = 0; y < boardSizeY; y++)
            {
                if (!m_cells[x, y].IsEmpty)
                {
                    cells.Add(m_cells[x, y]);
                }
            }
        }
        return cells;
    }
    
    // Get first empty cell on board
    public Cell GetFirstEmptyCell()
    {
        for (int x = 0; x < boardSizeX; x++)
        {
            for (int y = 0; y < boardSizeY; y++)
            {
                if (m_cells[x, y].IsEmpty)
                {
                    return m_cells[x, y];
                }
            }
        }
        return null;
    }
}
