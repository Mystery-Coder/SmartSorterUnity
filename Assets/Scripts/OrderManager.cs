using System.Collections.Generic;
using UnityEngine;

/// <summary>Creates timed customer orders and matches scanned blocks to them.</summary>
public class OrderManager : MonoBehaviour
{
    [System.Serializable]
    public class OrderLine
    {
        public BlockInfo.Shape shape;
        public BlockInfo.BlockColor colour;
        public BlockInfo.BlockSize size;
        public int quantity;
        [System.NonSerialized] public int reserved;
        [System.NonSerialized] public int delivered;

        public bool HasSpace => delivered + reserved < quantity;
        public string Description => quantity + " " + size + " " + colour + " " + shape + (quantity == 1 ? "" : "s");
    }

    [System.Serializable]
    public class CustomerOrder
    {
        public int id;
        public float deadline;
        public List<OrderLine> lines = new();
        [System.NonSerialized] public bool failed;

        public bool Complete
        {
            get
            {
                foreach (OrderLine line in lines)
                    if (line.delivered < line.quantity)
                        return false;
                return true;
            }
        }

        public string Description
        {
            get
            {
                string text = "";
                for (int i = 0; i < lines.Count; i++)
                {
                    if (i > 0) text += " + ";
                    text += lines[i].Description;
                }
                return text;
            }
        }
    }

    [Header("Runtime Orders")]
    public List<CustomerOrder> activeOrders = new();
    public int completedOrders;
    public int failedOrders;
    public int lateOrders;
    public int score;

    private FactorySettings settings;
    private int nextOrderId = 1;

    public int ActiveOrderCount => activeOrders.Count;
    public float OverallScore => score;

    private void Start()
    {
        settings = FindAnyObjectByType<FactorySettings>();
        ResetOrders();
    }

    private void Update()
    {
        for (int i = activeOrders.Count - 1; i >= 0; i--)
        {
            CustomerOrder order = activeOrders[i];
            if (Time.time < order.deadline)
                continue;

            failedOrders++;
            if (!order.Complete)
                lateOrders++;
            score -= order.Complete ? 0 : 50;
            activeOrders.RemoveAt(i);
            GenerateOrder();
        }
    }

    public void ApplySettings(FactorySettings newSettings)
    {
        settings = newSettings;
        while (activeOrders.Count < settings.orderCount)
            GenerateOrder();
        while (activeOrders.Count > settings.orderCount)
            activeOrders.RemoveAt(activeOrders.Count - 1);
    }

    /// <summary>Returns whether any open order still needs this exact block.</summary>
    public bool IsNeeded(BlockInfo block)
    {
        if (block == null || block.defective)
            return false;

        foreach (CustomerOrder order in activeOrders)
            foreach (OrderLine line in order.lines)
                if (line.HasSpace && Matches(line, block))
                    return true;
        return false;
    }

    /// <summary>Claims the earliest-deadline line that matches a scanned, non-defective block.</summary>
    public bool TryClaimBlock(SortableBlock block)
    {
        if (block == null || block.GetComponent<BlockInfo>() == null || block.GetComponent<BlockInfo>().defective)
            return false;

        BlockInfo info = block.GetComponent<BlockInfo>();
        CustomerOrder selectedOrder = null;
        OrderLine selectedLine = null;
        int selectedLineIndex = -1;

        foreach (CustomerOrder order in activeOrders)
        {
            foreach (OrderLine line in order.lines)
            {
                if (!line.HasSpace || !Matches(line, info))
                    continue;
                if (selectedOrder == null || order.deadline < selectedOrder.deadline)
                {
                    selectedOrder = order;
                    selectedLine = line;
                    selectedLineIndex = order.lines.IndexOf(line);
                }
            }
        }

        if (selectedOrder == null)
            return false;

        selectedLine.reserved++;
        block.orderClaimed = true;
        block.claimedOrderId = selectedOrder.id;
        block.claimedOrderLineIndex = selectedLineIndex;
        return true;
    }

    public void RegisterDelivered(SortableBlock block)
    {
        if (block == null || !block.orderClaimed)
            return;

        CustomerOrder order = FindOrder(block.claimedOrderId);
        if (order == null || block.claimedOrderLineIndex < 0 || block.claimedOrderLineIndex >= order.lines.Count)
            return;

        OrderLine line = order.lines[block.claimedOrderLineIndex];
        line.reserved = Mathf.Max(0, line.reserved - 1);
        line.delivered++;
        block.orderClaimed = false;

        if (!order.Complete)
            return;

        completedOrders++;
        score += 100;
        activeOrders.Remove(order);
        GenerateOrder();
    }

    public void RegisterRecycled(SortableBlock block)
    {
        if (block != null)
            block.orderClaimed = false;
    }

    public void ResetOrders()
    {
        activeOrders.Clear();
        completedOrders = 0;
        failedOrders = 0;
        lateOrders = 0;
        score = 0;
        nextOrderId = 1;
        int count = settings != null ? settings.orderCount : 3;
        for (int i = 0; i < count; i++)
            GenerateOrder();
    }

    private void GenerateOrder()
    {
        int lineCount = settings != null ? settings.orderSize : 2;
        float timeLimit = settings != null ? settings.orderTimeLimit : 45f;
        CustomerOrder order = new CustomerOrder { id = nextOrderId++, deadline = Time.time + timeLimit };
        for (int i = 0; i < Mathf.Max(1, lineCount); i++)
        {
            order.lines.Add(new OrderLine
            {
                shape = (BlockInfo.Shape)Random.Range(0, 3),
                colour = (BlockInfo.BlockColor)Random.Range(0, 3),
                size = (BlockInfo.BlockSize)Random.Range(0, 3),
                quantity = Random.Range(1, 3)
            });
        }
        activeOrders.Add(order);
    }

    private CustomerOrder FindOrder(int id)
    {
        foreach (CustomerOrder order in activeOrders)
            if (order.id == id)
                return order;
        return null;
    }

    private static bool Matches(OrderLine line, BlockInfo info)
    {
        return line.shape == info.shape && line.colour == info.blockColor && line.size == info.blockSize;
    }



    private void OnGUI()
    {
        // Keep orders to the lower-left so the factory and arm remain visible.
        const float panelX = 12f;
        const float panelY = 440f;
        const float panelWidth = 440f;
        GUI.Box(new Rect(panelX, panelY, panelWidth, 230f), "Customer Orders");
        float y = panelY + 30f;
        foreach (CustomerOrder order in activeOrders)
        {
            float seconds = Mathf.Max(0f, order.deadline - Time.time);
            GUI.Label(new Rect(panelX + 12f, y, 410f, 20f), "#" + order.id + "  deadline: " + seconds.ToString("F0") + "s");
            y += 20f;
            foreach (OrderLine line in order.lines)
            {
                GUI.Label(new Rect(panelX + 22f, y, 285f, 18f),
                    line.Description + "  (" + line.delivered + "/" + line.quantity + ")");
                DrawProgressBar(new Rect(panelX + 315f, y + 1f, 105f, 15f), line.delivered, line.quantity);
                y += 18f;
            }
            if (y > panelY + 190f) break;
        }

        GUI.Label(new Rect(panelX + 12f, panelY + 207f, 410f, 20f),
            "Completed: " + completedOrders + "  Failed: " + failedOrders +
            "  Late: " + lateOrders + "  Score: " + score);
    }

    private void DrawProgressBar(Rect rect, int value, int maximum)
    {
        float progress = maximum > 0 ? Mathf.Clamp01((float)value / maximum) : 0f;
        Color previous = GUI.color;
        GUI.color = new Color(0.25f, 0.25f, 0.25f, 1f);
        GUI.Box(rect, GUIContent.none);
        if (progress > 0f)
        {
            GUI.color = progress >= 1f ? Color.green : Color.yellow;
            GUI.Box(new Rect(rect.x + 2f, rect.y + 2f, (rect.width - 4f) * progress, rect.height - 4f), GUIContent.none);
        }
        GUI.color = previous;
    }
}
