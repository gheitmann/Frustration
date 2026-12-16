#region Copyright (C) 2005-2010 Team MediaPortal

/* 
 *	Copyright (C) 2005-2010 Team MediaPortal
 *	http://www.team-mediaportal.com
 *
 *  This Program is free software; you can redistribute it and/or modify
 *  it under the terms of the GNU General Public License as published by
 *  the Free Software Foundation; either version 2, or (at your option)
 *  any later version.
 *   
 *  This Program is distributed in the hope that it will be useful,
 *  but WITHOUT ANY WARRANTY; without even the implied warranty of
 *  MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the
 *  GNU General Public License for more details.
 *   
 *  You should have received a copy of the GNU General Public License
 *  along with GNU Make; see the file COPYING.  If not, write to
 *  the Free Software Foundation, 675 Mass Ave, Cambridge, MA 02139, USA. 
 *  http://www.gnu.org/copyleft/gpl.html
 *
 */
#endregion

using System;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Text;

using MediaPortal.GUI.Library;
using Action = MediaPortal.GUI.Library.Action;
using MediaPortal.Dialogs;
using MediaPortal.Util;
using MediaPortal.Configuration;

using System.Threading;

namespace Frustration
{
  public static class Players
  {
    public static int[] playersType = { 1, 2, 0, 0 };
    public static string[] playersNames = { "Player 1", String.Empty, String.Empty, String.Empty };
  }

  [PluginIcons("Frustration.ma.png", "Frustration.ma_disabled.png")]
  public class MyFrustration : GUIWindow, ISetupForm
  {
    #region private declarations
    cFieldsEngine engine = cFieldsEngine.GetInstance();
    Thread GameTick;

    private System.Windows.Forms.Timer DrawTick = new System.Windows.Forms.Timer();

    private static OnActionHandler ah;

    private string xPath = "";
    private bool startup = false;

    private int wait = 0;

    private bool boolDiced = false;
    public static int[] playersType = { 1, 0, 0, 0 };
    public static string[] playersNames = { "", "", "", "" };

    #endregion

    #region SkinControl

    [SkinControlAttribute(2)]
    protected GUIButtonControl btnStart = null;
    [SkinControlAttribute(3)]
    protected GUIButtonControl btnDice = null;
    [SkinControlAttribute(5)]
    protected GUICheckButton btnSound = null;
    //[SkinControlAttribute(6)]
    //protected GUIButtonControl btnMode = null;
    [SkinControlAttribute(10)]
    protected GUIButtonControl btnWhatsThis = null;
    [SkinControlAttribute(11)]
    protected GUIButtonControl btnPlayer1 = null;
    [SkinControlAttribute(12)]
    protected GUIButtonControl btnPlayer2 = null;
    [SkinControlAttribute(13)]
    protected GUIButtonControl btnPlayer3 = null;
    [SkinControlAttribute(14)]
    protected GUIButtonControl btnPlayer4 = null;
    #endregion

    #region ISetupForm Members

    // Returns the name of the plugin which is shown in the plugin menu 
    public string PluginName()
    {
      return "Frustration";
    }

    // Returns the description of the plugin is shown in the plugin menu 
    public string Description()
    {
      return "Frustration is a popular game. Your goal is to move all 4 stones into the targets.";
    }

    // Returns the author of the plugin which is shown in the plugin menu 
    public string Author()
    {
      return "Mark Koenig (kroko) 2009";
    }

    // show the setup dialog 
    public void ShowPlugin()
    {
      //MessageBox.Show("Nothing to configure, this is just an example");
    }

    // Indicates whether plugin can be enabled/disabled 
    public bool CanEnable()
    {
      return true;
    }

    // get ID of windowplugin belonging to this setup 
    public int GetWindowId()
    {
      return GetID;
    }

    // Indicates if plugin is enabled by default; 
    public bool DefaultEnabled()
    {
      return true;
    }

    // indicates if a plugin has its own setup screen 
    public bool HasSetup()
    {
      return false;
    }

    /// <summary> 
    /// If the plugin should have its own button on the main menu of MediaPortal then it 
    /// should return true to this method, otherwise if it should not be on home 
    /// it should return false 
    /// </summary> 
    /// <param name="strButtonText">text the button should have</param> 
    /// <param name="strButtonImage">image for the button, or empty for default</param> 
    /// <param name="strButtonImageFocus">image for the button, or empty for default</param> 
    /// <param name="strPictureImage">subpicture for the button or empty for none</param> 
    /// <returns>true : plugin needs its own button on home 
    /// false : plugin does not need its own button on home</returns> 
    public bool GetHome(out string strButtonText, out string strButtonImage, out string strButtonImageFocus, out string strPictureImage)
    {
      strButtonText = "Frustration";
      strButtonImage = String.Empty;
      strButtonImageFocus = String.Empty;
      strPictureImage = @"hover_my frustration.png";
      return true;
    }

    #endregion

    #region Overrides

    public override int GetID
    {
      get
      {
        return 32647501;
      }
      set
      {
        base.GetID = value;
      }
    }
    public override bool Init()
    {
      bool result = Load(GUIGraphicsContext.Skin + @"\MyFrustration.xml");
      if (ah == null) ah = new OnActionHandler(OnAction2);
      LoadSettings();
      return result;
    }
    protected override void OnPageLoad()
    {
      using (MediaPortal.Profile.Settings xmlreader = new MediaPortal.Profile.Settings(Config.GetFile(Config.Dir.Config, "MediaPortal.xml")))
      {
        xPath = xmlreader.GetValue("skin", "name");
        xPath = Config.GetFolder(MediaPortal.Configuration.Config.Dir.Skin) + "\\" + xPath + "\\Media\\Frustration\\";
      }

      GUIPropertyManager.SetProperty("#currentmodule", "Frustration");

      LoadSettings();

      if (!startup)
      {
        startup = true;
        GUIPropertyManager.SetProperty("#F" + (800), xPath + "w6.png");
        GUIPropertyManager.SetProperty("#NF" + (800), xPath + "w6.png");

        GUIPropertyManager.SetProperty("#header_label", "Frustration");

        GUIPropertyManager.SetProperty("#frust_Player", "Player 1");
        GUIPropertyManager.SetProperty("#frust_Try", "Try 1 from 3");

        engine.NewGame();
      }

      GameTick = new Thread(GameTick_Tick);
      GameTick.Start();

      DrawTick.Tick -= new EventHandler(DrawTick_Tick);
      DrawTick.Tick += new EventHandler(DrawTick_Tick);
      DrawTick.Interval = 40;
      DrawTick.Start();

      GUIGraphicsContext.OnNewAction -= ah;
      GUIGraphicsContext.OnNewAction += ah;

      UpdateButtonStates();
      Draw();

      base.OnPageLoad();
    }

    protected override void OnPageDestroy(int new_windowId)
    {
      GUIGraphicsContext.OnNewAction -= ah;

      GameTick.Abort();

      SaveSettings();
    }
    protected override void OnClicked(int controlId, GUIControl control, MediaPortal.GUI.Library.Action.ActionType actionType)
    {
      if (control == btnStart)
      {
        OnBtnNewGame();
      }
      if (control == btnDice)
      {
        OnBtnDice();
      }
      //if (control == btnMode)
      //{
      //    OnBtnMode();
      //}
      if (control == btnPlayer1)
      {
        OnPlayer(1);
      }
      if (control == btnPlayer2)
      {
        OnPlayer(2);
      }
      if (control == btnPlayer3)
      {
        OnPlayer(3);
      }
      if (control == btnPlayer4)
      {
        OnPlayer(4);
      }
      if (control == btnSound)
      {
        OnBtnSound();
      }
      if (control == btnWhatsThis)
      {
        GUIDialogText dlg = (GUIDialogText)GUIWindowManager.GetWindow((int)GUIWindow.Window.WINDOW_DIALOG_TEXT);
        dlg.SetHeading("What's frustration");
        dlg.SetText("Frustration is a popular game. Your goal is to\n" +
                    "move all 4 stones into the targets. If possible\n" +
                    "you must move a stone. Also the start needs to\n" +
                    "be cleared first. If you dice a 6 you can dice\n" +
                    "again. If there is no move left you get 3 tries.\n\n" +
                    "Good luck.\nkroko 2009");
        dlg.DoModal(GetID);
      }

    }

    protected override void OnShowContextMenu()
    {
      base.OnShowContextMenu();
    }

    #endregion

    #region Actions
    public override void OnAction(Action action)
    {
      base.OnAction(action);
    }
    public void OnAction2(Action action)
    {
      switch (action.wID)
      {
        case Action.ActionType.ACTION_KEY_PRESSED:
          switch (action.m_key.KeyChar)
          {
            case '1':
              //if ((engine.SetStone) && (engine.ActualPlayer == 1)) engine.SetDice(1);
              if ((engine.SetStone) && (Players.playersType[engine.ActualPlayer - 1] == 1)) engine.SetDice(1);
              break;
            case '2':
              if ((engine.SetStone) && (Players.playersType[engine.ActualPlayer - 1] == 1)) engine.SetDice(2);
              break;
            case '3':
              if ((engine.SetStone) && (Players.playersType[engine.ActualPlayer - 1] == 1)) engine.SetDice(3);
              break;
            case '4':
              if ((engine.SetStone) && (Players.playersType[engine.ActualPlayer - 1] == 1)) engine.SetDice(4);
              break;
            case '0':
              if ((!engine.SetStone) && (Players.playersType[engine.ActualPlayer - 1] == 1)) { engine.Dice(); boolDiced = true; }
              break;
          }
          break;
      }
    }
    #endregion

    private void OnBtnNewGame()
    {
      bool dlgConfirmed = true;
      if (boolDiced)
      {
        GUIDialogYesNo dlg = (GUIDialogYesNo)GUIWindowManager.GetWindow((int)GUIWindow.Window.WINDOW_DIALOG_YES_NO);
        dlg.SetHeading("New game");
        dlg.SetLine(1, "Do you really want to start");
        dlg.SetLine(2, "a new game?");
        dlg.SetLine(3, "");
        dlg.DoModal(GetID);
        dlgConfirmed = dlg.IsConfirmed;
      }

      if (dlgConfirmed)
      {
        engine.NewGame();
        boolDiced = false;
        Draw();
      }
    }
    private void OnBtnDice()
    {
      bool boolOK = false;
      for (int i = 0; i < Players.playersType.Length - 1; i++)
      {
        if (Players.playersType[i] == 1 || Players.playersType[i] == 2)
          boolOK = true;
      }
      if (boolOK) boolDiced = true;

      //if ((engine.ActualPlayer == 1) && (!engine.SetStone))
      if ((Players.playersType[engine.ActualPlayer - 1] == 1) && (!engine.SetStone))
      {
        engine.Dice();
        boolDiced = true;
      }

    }
    private void OnBtnMode()
    { // not used anymore
      bool dlgConfirmed = changePlayersDlg();

      if (dlgConfirmed)
      {
        if (engine.ActualMode == 2)
          engine.ActualMode = 4;
        else
          engine.ActualMode = 2;
        engine.NewGame();
        boolDiced = false;

        UpdateButtonStates();
        Draw();
      }
    }

    private bool changePlayersDlg()
    {
      bool dlgConfirmed = true;
      if (boolDiced)
      {
        GUIDialogYesNo dlg = (GUIDialogYesNo)GUIWindowManager.GetWindow((int)GUIWindow.Window.WINDOW_DIALOG_YES_NO);
        dlg.SetHeading("Change players");
        dlg.SetLine(1, "Do you really want to change the");
        dlg.SetLine(2, "players in the game? The game");
        dlg.SetLine(3, "will be restarted.");
        dlg.DoModal(GetID);
        dlgConfirmed = dlg.IsConfirmed;
      }
      return dlgConfirmed;
    }

    private void OnBtnSound()
    {
      engine.Sound = btnSound.Selected;
      UpdateButtonStates();
    }

    private void UpdateButtonStates()
    {
      btnSound.Selected = engine.Sound;
      //btnMode.Label = engine.ActualMode.ToString() + " Player";
      btnPlayer1.Label = "1: " + getPlayerStr(1, false);
      btnPlayer2.Label = "2: " + getPlayerStr(2, false);
      btnPlayer3.Label = "3: " + getPlayerStr(3, false);
      btnPlayer4.Label = "4: " + getPlayerStr(4, false);
    }

    private void GameTick_Tick()
    {
      while (true)
      {
        try
        {
          engine.ProgressEngine();

          //if ((engine.ActualPlayer == 1) && (engine.ActualTries == 0) &&
          if ((Players.playersType[engine.ActualPlayer - 1] == 1) && (engine.ActualTries == 0) &&
             (!engine.AnimateIsOn) && (!engine.SetStone))
            engine.NextPlayer();

          //if ((engine.ActualPlayer > 1) && (!engine.AnimateIsOn))
          if ((boolDiced) && (Players.playersType[engine.ActualPlayer - 1] == 2) && (!engine.AnimateIsOn))
            wait++;

          if (wait > 10)
          {
            wait = 0;
            if ((engine.ActualTries > 0) &&
               (!engine.AnimateIsOn) && (!engine.SetStone))
              engine.Dice();
            if (engine.SetStone)
              engine.SetDice(0);
            if ((engine.ActualTries == 0) && (!engine.SetStone))
              engine.NextPlayer();
          }
          Thread.Sleep(60);
        }
        catch { }
      }
    }

    private void DrawTick_Tick(object sender, EventArgs e)
    {
      Draw();
    }

    private void Draw()
    {
      #region init targets
      for (int i = 0; i < 4; i++)
      {
        int[] targ = engine.GetInTraget(i + 1);

        for (int j = 0; j < 4; j++)
        {
          string s = "";
          if (i == 0) s = "pos_l_bl.png";
          if (i == 1) s = "pos_l_gn.png";
          if (i == 2) s = "pos_l_ye.png";
          if (i == 3) s = "pos_l_rd.png";

          GUIPropertyManager.SetProperty("#F" + (600 + (i * 10) + j), xPath + s);
          GUIPropertyManager.SetProperty("#NF" + (600 + (i * 10) + j), xPath + s);

          if (i == 0) s = "pos_bl.png";
          if (i == 1) s = "pos_gn.png";
          if (i == 2) s = "pos_ye.png";
          if (i == 3) s = "pos_rd.png";

          if (targ[j] != 0)
          {
            GUIPropertyManager.SetProperty("#F" + (600 + (i * 10) + j), xPath + s);
            GUIPropertyManager.SetProperty("#NF" + (600 + (i * 10) + j), xPath + s);
          }
        }
      }
      #endregion
      #region show InHome
      for (int i = 0; i < 4; i++)
      {
        int x = engine.GetInHome(i + 1);
        for (int j = 0; j < 4; j++)
        {
          string s = "";
          if (i == 0) s = "bl.png";
          if (i == 1) s = "gn.png";
          if (i == 2) s = "ye.png";
          if (i == 3) s = "rd.png";

          if (x >= j + 1)
          {
            GUIPropertyManager.SetProperty("#F" + (700 + (i * 10) + j), xPath + "pos_" + s);
            GUIPropertyManager.SetProperty("#NF" + (700 + (i * 10) + j), xPath + "pos_" + s);
          }
          else
          {
            GUIPropertyManager.SetProperty("#F" + (700 + (i * 10) + j), xPath + "pos_l_" + s);
            GUIPropertyManager.SetProperty("#NF" + (700 + (i * 10) + j), xPath + "pos_l_" + s);
          }
        }
      }
      #endregion
      #region show fields
      for (int i = 0; i < 40; i++)
      {
        cFieldsEngine.fieldDef x = engine.GetField(i);

        string s = "pos_wh.png";

        // pre set start point
        if (i == 0) s = "pos_l_bl.png";
        if (i == 10) s = "pos_l_gn.png";
        if (i == 20) s = "pos_l_ye.png";
        if (i == 30) s = "pos_l_rd.png";

        switch (x.PlayerOnField)
        {
          case 1:
            s = "pos_bl.png";
            break;
          case 2:
            s = "pos_gn.png";
            break;
          case 3:
            s = "pos_ye.png";
            break;
          case 4:
            s = "pos_rd.png";
            break;
        }
        switch (x.PlayerOnMove)
        {
          case 1:
            s = "pos_bl.png";
            break;
          case 2:
            s = "pos_gn.png";
            break;
          case 3:
            s = "pos_ye.png";
            break;
          case 4:
            s = "pos_rd.png";
            break;
        }
        switch (x.PlayerOnReturn)
        {
          case 1:
            s = "pos_bl.png";
            break;
          case 2:
            s = "pos_gn.png";
            break;
          case 3:
            s = "pos_ye.png";
            break;
          case 4:
            s = "pos_rd.png";
            break;
        }
        GUIPropertyManager.SetProperty("#F" + (500 + i), xPath + s);
        GUIPropertyManager.SetProperty("#NF" + (500 + i), xPath + s);

        int[,] f = engine.GetPlayerMoves(engine.ActualPlayer);
        for (int j = 0; j < 4; j++)
        {
          if (f[j, 1] != 0)
          {
            string images = "pos_";
            if (engine.ActualPlayer == 1)
              images += "bl";
            else if (engine.ActualPlayer == 2)
              images += "gn";
            else if (engine.ActualPlayer == 3)
              images += "ye";
            else if (engine.ActualPlayer == 4)
              images += "rd";

            GUIPropertyManager.SetProperty("#F" + (500 + f[j, 0]), xPath + images + (j + 1) + ".png");
            GUIPropertyManager.SetProperty("#NF" + (500 + f[j, 0]), xPath + images + (j + 1) + ".png");
          }
        }
      }
      #endregion
      #region show dice and text
      GUIPropertyManager.SetProperty("#F" + (800), xPath + "w" + engine.DiceValue + ".png");
      GUIPropertyManager.SetProperty("#NF" + (800), xPath + "w" + engine.DiceValue + ".png");

      //GUIPropertyManager.SetProperty("#frust_Player", "Player " + engine.ActualPlayer.ToString());
      string playerStr = getPlayerStr(engine.ActualPlayer, false);

      GUIPropertyManager.SetProperty("#frust_Player", playerStr);

      if ((engine.ActualTries > 0) && (!engine.SetStone))
        GUIPropertyManager.SetProperty("#frust_Try", "Tries left : " + engine.ActualTries);
      if (engine.SetStone)
        GUIPropertyManager.SetProperty("#frust_Try", "Set stone");
      if ((engine.ActualTries == 0) && (!engine.SetStone) && (!engine.AnimateIsOn))
        GUIPropertyManager.SetProperty("#frust_Try", "Next player");

      int pl = engine.GetWhoWin;
      if (pl != 0)
      {
        playerStr = getPlayerStr(pl, true);
        GUIPropertyManager.SetProperty("#frust_Player", "GAME OVER");
        //GUIPropertyManager.SetProperty("#frust_Try", "Player " + pl + " wins");
        GUIPropertyManager.SetProperty("#frust_Try", playerStr + " wins");
      }
      #endregion
    }

    private string getPlayerStr(int player, bool onlyName)
    {
      string playerStr = String.Empty;
      if (player == 1)
        playerStr = "Blue/";
      else if (player == 2)
        playerStr = "Green/";
      else if (player == 3)
        playerStr = "Yellow/";
      else if (player == 4)
        playerStr = "Red/";

      if (Players.playersType[player - 1] == 2)
        playerStr += "Computer";
      else if (Players.playersType[player - 1] != 1 && Players.playersType[player - 1] != 2)
        playerStr += "None";
      else if (String.IsNullOrEmpty(Players.playersNames[player - 1]))
        playerStr += "Human";
      else
        playerStr += Players.playersNames[player - 1];
      return playerStr;
    }

    private void OnPlayer(int player)
    {
      GUIDialogMenu dlgSel = (GUIDialogMenu)GUIWindowManager.GetWindow((int)GUIWindow.Window.WINDOW_DIALOG_MENU);
      if (dlgSel != null)
      {
        dlgSel.Reset();

        dlgSel.Add("None");
        dlgSel.Add("Human");
        dlgSel.Add("Computer");
        dlgSel.SetHeading(player + ": " + getPlayerStr(player, false));

        //dlgSel.SelectedId = Players.playersType[player - 1] + 1;
        dlgSel.SelectedLabel = Players.playersType[player - 1];

        dlgSel.DoModal(GetID);

        if (dlgSel.SelectedId != -1) // if not escape
        {
          int liSelectedIdx = dlgSel.SelectedId;

          bool dlgConfirmed = false;
          if (Players.playersType[player - 1] + 1 != liSelectedIdx && liSelectedIdx != 2)
          {
            dlgConfirmed = changePlayersDlg();
          }

          //(!(liSelectedIdx == 2 && !boolDiced && !dlgConfirmed)) || 
          //if (liSelectedIdx == 2 && !dlgConfirmedCalled && !boolDiced)
          //    dlgConfirmed = true;
          if (liSelectedIdx != 2 && !dlgConfirmed) return;

          if (liSelectedIdx == 1)
          {
            Players.playersType[player - 1] = 0;
            Players.playersNames[player - 1] = String.Empty;
            SaveSettings();
          }
          else if (liSelectedIdx == 2)
          {
            string name = Players.playersNames[player - 1];
            if (GetUserInputString(ref name, false))
            {
              if (Players.playersNames[player - 1] != name)
              {
                dlgConfirmed = changePlayersDlg();
              }
              if (dlgConfirmed)
              {
                Players.playersType[player - 1] = 1;
                Players.playersNames[player - 1] = name;
              }
            }
            SaveSettings();
          }
          else if (liSelectedIdx == 3)
          {
            Players.playersType[player - 1] = 2;
            Players.playersNames[player - 1] = String.Empty;
            SaveSettings();
          }
          if (dlgConfirmed)
          {
            engine.NewGame();
            boolDiced = false;
            UpdateButtonStates();
            Draw();
          }
        }
      }
    }

    private bool GetUserInputString(ref string sString, bool isPassword)
    {
      VirtualKeyboard keyBoard = (VirtualKeyboard)GUIWindowManager.GetWindow((int)GUIWindow.Window.WINDOW_VIRTUAL_KEYBOARD);
      keyBoard.Reset();
      keyBoard.IsSearchKeyboard = true;
      if (!isPassword)
        keyBoard.Text = sString;
      keyBoard.Password = isPassword;
      keyBoard.DoModal(GetID);
      if (keyBoard.IsConfirmed)
      {
        if (isPassword)
          sString = keyBoard.Text;
        else
          sString = keyBoard.Text;
      }
      return keyBoard.IsConfirmed;
    }

    protected void SaveSettings()
    {
      using (MediaPortal.Profile.Settings xmlwriter = new MediaPortal.Profile.Settings(Config.GetFile(Config.Dir.Config, "MediaPortal.xml")))
      {
        xmlwriter.SetValue("MyFrustration", "Player1Type", (int)Players.playersType[0]);
        xmlwriter.SetValue("MyFrustration", "Player1Name", Players.playersNames[0]);
        xmlwriter.SetValue("MyFrustration", "Player2Type", (int)Players.playersType[1]);
        xmlwriter.SetValue("MyFrustration", "Player2Name", Players.playersNames[1]);
        xmlwriter.SetValue("MyFrustration", "Player3Type", (int)Players.playersType[2]);
        xmlwriter.SetValue("MyFrustration", "Player3Name", Players.playersNames[2]);
        xmlwriter.SetValue("MyFrustration", "Player4Type", (int)Players.playersType[3]);
        xmlwriter.SetValue("MyFrustration", "Player4Name", Players.playersNames[3]);
      }
    }
    private void LoadSettings()
    {
      using (MediaPortal.Profile.Settings xmlreader = new MediaPortal.Profile.Settings(Config.GetFile(Config.Dir.Config, "MediaPortal.xml")))
      {
        Players.playersType[0] = xmlreader.GetValueAsInt("MyFrustration", "Player1Type", 1);
        Players.playersType[1] = xmlreader.GetValueAsInt("MyFrustration", "Player2Type", 2);
        Players.playersType[2] = xmlreader.GetValueAsInt("MyFrustration", "Player3Type", 0);
        Players.playersType[3] = xmlreader.GetValueAsInt("MyFrustration", "Player4Type", 0);

        Players.playersNames[0] = xmlreader.GetValueAsString("MyFrustration", "Player1Name", "Player 1");
        Players.playersNames[1] = xmlreader.GetValueAsString("MyFrustration", "Player2Name", String.Empty);
        Players.playersNames[2] = xmlreader.GetValueAsString("MyFrustration", "Player3Name", String.Empty);
        Players.playersNames[3] = xmlreader.GetValueAsString("MyFrustration", "Player4Name", String.Empty);
      }
    }

  }
}
