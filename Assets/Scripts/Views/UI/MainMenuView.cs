using System;
using Rpg.Contracts;
using UnityEngine;
using UnityEngine.UI;

public sealed class MainMenuView : MonoBehaviour, IMainMenuView
{
    public event Action StartRequested;
    public event Action ContinueRequested;
    public event Action ExitRequested;

    private Button continueButton;

    private void Awake()
    {
        BuildInterface();
    }

    public void SetContinueAvailable(bool available)
    {
        if (continueButton != null)
        {
            continueButton.interactable = available;
        }
    }

    private void BuildInterface()
    {
        RuntimeUiFactory.EnsureEventSystem();

        GameObject canvasObject = RuntimeUiFactory.CreateCanvas("MainMenuCanvas", 0);
        canvasObject.transform.SetParent(transform, false);

        Image background = RuntimeUiFactory.CreateImage(
            "Background",
            canvasObject.transform,
            new Color(0.025f, 0.04f, 0.08f, 1f));
        RuntimeUiFactory.Stretch(background.rectTransform);

        Image glow = RuntimeUiFactory.CreateImage(
            "CenterGlow",
            background.transform,
            new Color(0.08f, 0.22f, 0.32f, 0.7f));
        RuntimeUiFactory.SetRect(glow.rectTransform, new Vector2(720f, 600f), Vector2.zero);

        Text title = RuntimeUiFactory.CreateText(
            "Title",
            background.transform,
            "RPG 战斗",
            64,
            FontStyle.Bold,
            Color.white);
        RuntimeUiFactory.SetRect(title.rectTransform, new Vector2(700f, 100f), new Vector2(0f, 170f));

        Text subtitle = RuntimeUiFactory.CreateText(
            "Subtitle",
            background.transform,
            "进入游戏",
            22,
            FontStyle.Normal,
            new Color(0.55f, 0.82f, 0.95f));
        RuntimeUiFactory.SetRect(subtitle.rectTransform, new Vector2(500f, 50f), new Vector2(0f, 105f));

        Button startButton = RuntimeUiFactory.CreateButton(
            "StartGameButton",
            background.transform,
            "开始游戏",
            new Vector2(0f, 55f));
        startButton.onClick.AddListener(NotifyStartRequested);

        continueButton = RuntimeUiFactory.CreateButton(
            "ContinueButton",
            background.transform,
            "继续游戏",
            new Vector2(0f, -35f));
        continueButton.onClick.AddListener(NotifyContinueRequested);

        Button exitButton = RuntimeUiFactory.CreateButton(
            "ExitButton",
            background.transform,
            "退出游戏",
            new Vector2(0f, -125f));
        exitButton.onClick.AddListener(NotifyExitRequested);
    }

    private void NotifyStartRequested() => StartRequested?.Invoke();
    private void NotifyContinueRequested() => ContinueRequested?.Invoke();
    private void NotifyExitRequested() => ExitRequested?.Invoke();
}
