using System;
using Rpg.Contracts;
using UnityEngine;
using UnityEngine.UI;

public sealed class BattleResultView : MonoBehaviour, IBattleResultView
{
    public event Action RetryRequested;
    public event Action MainMenuRequested;

    private GameObject panelObject;
    private Text titleText;

    private void Awake()
    {
        BuildInterface();
        SetVisible(false);
    }

    public void Show(BattleResult result)
    {
        if (titleText != null)
        {
            titleText.text = result == BattleResult.Victory ? "胜利" : "失败";
        }

        SetVisible(true);
    }

    public void SetVisible(bool visible)
    {
        panelObject?.SetActive(visible);
    }

    private void BuildInterface()
    {
        RuntimeUiFactory.EnsureEventSystem();
        GameObject canvasObject = RuntimeUiFactory.CreateCanvas("BattleResultCanvas", 100);
        canvasObject.transform.SetParent(transform, false);

        Image panel = RuntimeUiFactory.CreateImage(
            "ResultPanel",
            canvasObject.transform,
            new Color(0.01f, 0.015f, 0.03f, 0.88f));
        RuntimeUiFactory.Stretch(panel.rectTransform);

        Image card = RuntimeUiFactory.CreateImage(
            "ResultCard",
            panel.transform,
            new Color(0.06f, 0.11f, 0.17f, 0.98f));
        RuntimeUiFactory.SetRect(card.rectTransform, new Vector2(640f, 430f), Vector2.zero);

        titleText = RuntimeUiFactory.CreateText(
            "ResultTitle",
            card.transform,
            "战斗结束",
            58,
            FontStyle.Bold,
            Color.white);
        RuntimeUiFactory.SetRect(titleText.rectTransform, new Vector2(560f, 100f), new Vector2(0f, 105f));

        Button retryButton = RuntimeUiFactory.CreateButton(
            "RetryButton",
            card.transform,
            "重新挑战",
            Vector2.zero);
        retryButton.onClick.AddListener(() => RetryRequested?.Invoke());

        Button mainButton = RuntimeUiFactory.CreateButton(
            "MainMenuButton",
            card.transform,
            "返回主菜单",
            new Vector2(0f, -95f));
        mainButton.onClick.AddListener(() => MainMenuRequested?.Invoke());

        panelObject = panel.gameObject;
    }
}
