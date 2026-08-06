using System;
using Rpg.Contracts;
using UnityEngine;
using UnityEngine.UI;

public sealed class PauseMenuView : MonoBehaviour, IBattlePauseView
{
    public event Action ResumeRequested;
    public event Action SaveMainRequested;
    public event Action SaveExitRequested;

    private GameObject panelObject;

    private void Awake()
    {
        BuildInterface();
        SetVisible(false);
    }

    public void SetVisible(bool visible)
    {
        panelObject?.SetActive(visible);
    }

    private void BuildInterface()
    {
        RuntimeUiFactory.EnsureEventSystem();
        GameObject canvasObject = RuntimeUiFactory.CreateCanvas("PauseCanvas", 200);
        canvasObject.transform.SetParent(transform, false);

        Image panel = RuntimeUiFactory.CreateImage(
            "PausePanel",
            canvasObject.transform,
            new Color(0.01f, 0.015f, 0.03f, 0.9f));
        RuntimeUiFactory.Stretch(panel.rectTransform);

        Image card = RuntimeUiFactory.CreateImage(
            "PauseCard",
            panel.transform,
            new Color(0.06f, 0.11f, 0.17f, 0.98f));
        RuntimeUiFactory.SetRect(card.rectTransform, new Vector2(640f, 500f), Vector2.zero);

        Text title = RuntimeUiFactory.CreateText(
            "PauseTitle",
            card.transform,
            "游戏暂停",
            52,
            FontStyle.Bold,
            Color.white);
        RuntimeUiFactory.SetRect(title.rectTransform, new Vector2(500f, 80f), new Vector2(0f, 160f));

        Button resumeButton = RuntimeUiFactory.CreateButton(
            "ResumeButton",
            card.transform,
            "继续游戏",
            new Vector2(0f, 60f));
        resumeButton.onClick.AddListener(() => ResumeRequested?.Invoke());

        Button mainButton = RuntimeUiFactory.CreateButton(
            "SaveMainButton",
            card.transform,
            "保存并返回主菜单",
            new Vector2(0f, -35f));
        mainButton.onClick.AddListener(() => SaveMainRequested?.Invoke());

        Button exitButton = RuntimeUiFactory.CreateButton(
            "SaveExitButton",
            card.transform,
            "保存并退出",
            new Vector2(0f, -130f));
        exitButton.onClick.AddListener(() => SaveExitRequested?.Invoke());

        panelObject = panel.gameObject;
    }
}
