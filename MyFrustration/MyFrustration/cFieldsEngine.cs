#region Copyright (C) 2005-2010 Team MediaPortal

/* 
 *	Copyright (C) 2005-20010 Team MediaPortal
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
using System.Collections.Generic;
using System.Text;
using System.Threading;

namespace Frustration
{
  class cFieldsEngine
  {
    #region private declarations
    private static cFieldsEngine instance = new cFieldsEngine();
    public struct fieldDef
    {
      public int PlayerOnField;       // one player on field
      public int PlayerOnMove;        // one player moves forward
      public int PlayerOnMoveValue;   // one player moves forward steps
      public int PlayerOnReturn;      // one player returns to home (0,10,20,30)
    }
    private fieldDef[] fields;
    private fieldDef[,] targets;

    private int[] InHome = { 4, 4, 4, 4 };
    private int[] StartPoint = { 0, 10, 20, 30 };
    private int[] PointToHome = { 39, 9, 19, 29 };

    private int actualPlayer;
    private int actualTries;
    private int actualMode = 2;

    private int diceValue = 6;
    private int actDiceTime = 0;
    private int diceTime = 10;
    private bool diceOn = false;

    private bool setStone = false;
    private bool gameOver = false;
    #endregion

    // singelton
    private cFieldsEngine()
    {
      fields = new fieldDef[40];
      targets = new fieldDef[4, 4];
    }
    public static cFieldsEngine GetInstance()
    {
      return instance;
    }

    // progress the engine
    public void ProgressEngine()
    {
      try
      {
        if (diceOn)
        {
          Random r = new Random();
          diceValue = r.Next(6) + 1;
          actDiceTime += 1;
        }

        if (actDiceTime >= diceTime)
        {
          System.Diagnostics.Debug.WriteLine("Player " + actualPlayer + " dices a " + diceValue);

          actDiceTime = 0;
          diceOn = false;

          if (diceValue != 6)
          {
            if (GetMovePossible())
              setStone = true;
            else
              setStone = false;
          }
          else
          {
            actualTries = 1;
            if (CheckNewStonePossible(actualPlayer))
            {
              SetNewPlayerStone(actualPlayer);
              setStone = false;
            }
            else
            {
              if (GetMovePossible())
                setStone = true;
              else
                setStone = false;
            }
          }
        }


        #region move stones
        // value is 0 , so set position
        for (int i = 0; i < fields.Length; i++)
        {
          if ((fields[i].PlayerOnMove != 0) && (fields[i].PlayerOnMoveValue == 0))
          {
            if (fields[i].PlayerOnField != 0)
            {
              OnRenderSound("punch.wav");
              Thread.Sleep(500);
              SetFieldReturn(i); // throw other
            }
            fields[i].PlayerOnField = fields[i].PlayerOnMove; // set player finished
            fields[i].PlayerOnMove = 0;
          }
        }
        // set finished in targets
        for (int i = 0; i < 4; i++)
        {
          for (int j = 0; j < 4; j++)
          {
            if ((targets[i, j].PlayerOnMove != 0) && (targets[i, j].PlayerOnMoveValue == 0))
            {
              targets[i, j].PlayerOnField = targets[i, j].PlayerOnMove;
              targets[i, j].PlayerOnMove = 0;
              if (GetWhoWin != 0) gameOver = true;
            }
          }
        }

        // move in Home
        for (int i = 0; i < 4; i++)
        {
          for (int j = 2; j >= 0; j--)
          {
            if ((targets[i, j].PlayerOnMove != 0) && (targets[i, j].PlayerOnMoveValue != 0))
            {
              targets[i, j + 1].PlayerOnMove = targets[i, j].PlayerOnMove;
              targets[i, j + 1].PlayerOnMoveValue = targets[i, j].PlayerOnMoveValue - 1;
              targets[i, j].PlayerOnMove = 0;
              targets[i, j].PlayerOnMoveValue = 0;

              OnRenderSound("tick.wav");
            }
          }
        }

        for (int i = fields.Length - 1; i >= 0; i--)
        {
          if (
              ((i == 9) && (fields[i].PlayerOnMove == 2) && (fields[i].PlayerOnMoveValue > 0)) ||
              ((i == 19) && (fields[i].PlayerOnMove == 3) && (fields[i].PlayerOnMoveValue > 0)) ||
              ((i == 29) && (fields[i].PlayerOnMove == 4) && (fields[i].PlayerOnMoveValue > 0)) ||
              ((i == 39) && (fields[i].PlayerOnMove == 1) && (fields[i].PlayerOnMoveValue > 0))
              )
          {
            targets[fields[i].PlayerOnMove - 1, 0].PlayerOnMove = fields[i].PlayerOnMove;
            targets[fields[i].PlayerOnMove - 1, 0].PlayerOnMoveValue = fields[i].PlayerOnMoveValue - 1;

            fields[i].PlayerOnMove = 0;
            fields[i].PlayerOnMoveValue = 0;

            OnRenderSound("tick.wav");

            // go to home
          }
          else
          {
            if (i < 39)
            {
              if ((fields[i].PlayerOnMove != 0) && (fields[i].PlayerOnMoveValue > 0))
              {
                fields[i + 1].PlayerOnMoveValue = fields[i].PlayerOnMoveValue - 1; // one step
                fields[i + 1].PlayerOnMove = fields[i].PlayerOnMove;
                fields[i].PlayerOnMoveValue = 0;
                fields[i].PlayerOnMove = 0;

                OnRenderSound("tick.wav");
              }
            }
          }
        }
        // player 1 can not pass 39 !
        if ((fields[39].PlayerOnMove != 0) && (fields[39].PlayerOnMove != 1) && (fields[39].PlayerOnMoveValue > 0))
        {
          fields[0].PlayerOnMoveValue = fields[39].PlayerOnMoveValue - 1; // one step
          fields[0].PlayerOnMove = fields[39].PlayerOnMove;
          fields[39].PlayerOnMoveValue = 0;
          fields[39].PlayerOnMove = 0;

          OnRenderSound("tick.wav");
        }
        #endregion

        #region returning players
        // erase returning player
        if (fields[0].PlayerOnReturn == 1)
        {
          InHome[0]++;
          fields[0].PlayerOnReturn = 0;
        }
        if (fields[10].PlayerOnReturn == 2)
        {
          InHome[1]++;
          fields[10].PlayerOnReturn = 0;
        }
        if (fields[20].PlayerOnReturn == 3)
        {
          InHome[2]++;
          fields[20].PlayerOnReturn = 0;
        }
        if (fields[30].PlayerOnReturn == 4)
        {
          InHome[3]++;
          fields[30].PlayerOnReturn = 0;
        }

        // first field copy
        if ((fields[0].PlayerOnReturn != 0) && (fields[0].PlayerOnReturn != 1))
        {
          fields[39].PlayerOnReturn = fields[0].PlayerOnReturn;
          fields[0].PlayerOnReturn = 0;
        }

        // move returning player
        for (int i = 1; i < fields.Length; i++)
        {
          if (fields[i].PlayerOnReturn != 0)
          {
            fields[i - 1].PlayerOnReturn = fields[i].PlayerOnReturn;
            fields[i].PlayerOnReturn = 0;

            OnRenderSound("tick.wav");
          }
        }

        #endregion
      }
      catch
      {
      }
    }

    // public for draw
    public fieldDef GetField(int FieldNo)
    {
      return fields[FieldNo];
    }
    public int GetInHome(int Player)
    {
      return InHome[Player - 1];
    }
    public int[] GetInTraget(int Player)
    {
      int[] ret = new int[4];
      for (int i = 0; i < 4; i++)
      {
        if ((targets[Player - 1, i].PlayerOnField != 0) || (targets[Player - 1, i].PlayerOnMove != 0))
          ret[i] = 1;
      }
      return ret;
    }
    ///<summary>
    /// get all possible moves from player 1
    ///</summary>
    public int[,] GetPlayerMoves(int actualPlayer)
    {
      // helper method to display 1,2,3,4 on fields
      // ret 4x pos / val
      int[,] ret = new int[4, 2];
      int cnt = 0;

      // check targets
      if ((targets[actualPlayer - 1, 2].PlayerOnField != 0) &&
          (targets[actualPlayer - 1, 3].PlayerOnField == 0))
      {
        ret[cnt, 0] = 102 + (10 * (actualPlayer - 1));
        ret[cnt, 1] = 5;
        cnt++;
      }
      if ((targets[actualPlayer - 1, 1].PlayerOnField != 0) &&
         ((targets[actualPlayer - 1, 2].PlayerOnField == 0) ||
          (targets[actualPlayer - 1, 3].PlayerOnField == 0)))
      {
        ret[cnt, 0] = 101 + (10 * (actualPlayer - 1));
        ret[cnt, 1] = 4;
        cnt++;
      }
      if ((targets[actualPlayer - 1, 0].PlayerOnField != 0) &&
         ((targets[actualPlayer - 1, 1].PlayerOnField == 0) ||
          (targets[actualPlayer - 1, 2].PlayerOnField == 0) ||
          (targets[actualPlayer - 1, 3].PlayerOnField == 0)))
      {
        ret[cnt, 0] = 100 + (10 * (actualPlayer - 1));
        ret[cnt, 1] = 3;
        cnt++;
      }
      // check fields

      int fieldEnd = 0;
      int i = 0;

      if (actualPlayer == 1)
      {
        fieldEnd = fields.Length - 1;
        i = fields.Length - 1;
      }
      else if (actualPlayer == 2)
      {
        fieldEnd = 9;
        i = 9;
      }
      else if (actualPlayer == 3)
      {
        fieldEnd = 19;
        i = 19;
      }
      else if (actualPlayer == 4)
      {
        fieldEnd = 29;
        i = 29;
      }

      do
      {
        if (fields[i].PlayerOnField == actualPlayer)
        {
          ret[cnt, 0] = i;
          ret[cnt, 1] = 1;
          cnt++;
        }

        i--;
        if (i < 0) i = fields.Length - 1;
      } while (i != fieldEnd);

      /*
      for (i = fields.Length - 1; i >= 0; i--)
      {
          if (fields[i].PlayerOnField == actualPlayer)
          {
              ret[cnt, 0] = i;
              ret[cnt, 1] = 1;
              cnt++;
          }
      }
      */
      return ret;
    }
    ///<summary>
    ///Set one field to return to home
    ///</summary>
    ///<remarks>
    ///field will be set as 'return' and animated through Process()
    ///</remarks>
    private void SetFieldReturn(int FieldNo)
    {
      System.Diagnostics.Debug.WriteLine("SetFieldReturn " + FieldNo);
      fields[FieldNo].PlayerOnReturn = fields[FieldNo].PlayerOnField;
      return;
    }
    ///<summary>
    ///Set a stone on a field to move ahead 'value' steps 
    ///</summary>
    ///<remarks>
    ///set is done without any check, field>100 helper values for targets
    ///</remarks>
    private void SetFieldOnMove(int FieldNo, int Value)
    {
      if (FieldNo < 100) // normal fields 1-40
      {
        System.Diagnostics.Debug.WriteLine("Player " + fields[FieldNo].PlayerOnField + ": SetFieldOnMove " + FieldNo + "=" + Value);
        if (fields[FieldNo].PlayerOnField != 0)
        {
          fields[FieldNo].PlayerOnMove = fields[FieldNo].PlayerOnField;
          fields[FieldNo].PlayerOnMoveValue = Value;
          fields[FieldNo].PlayerOnField = 0;
        }
      }
      else // targets fields 100,110,120,130
      {
        if ((FieldNo >= 100) && (FieldNo < 110))
        {
          int t = FieldNo - 100;
          targets[0, t].PlayerOnField = 0;
          targets[0, t].PlayerOnMove = 1;
          targets[0, t].PlayerOnMoveValue = Value;
        }
        if ((FieldNo >= 110) && (FieldNo < 120))
        {
          int t = FieldNo - 110;
          targets[1, t].PlayerOnField = 0;
          targets[1, t].PlayerOnMove = 2;
          targets[1, t].PlayerOnMoveValue = Value;
        }
        if ((FieldNo >= 120) && (FieldNo < 130))
        {
          int t = FieldNo - 120;
          targets[2, t].PlayerOnField = 0;
          targets[2, t].PlayerOnMove = 3;
          targets[2, t].PlayerOnMoveValue = Value;
        }
        if ((FieldNo >= 130) && (FieldNo < 140))
        {
          int t = FieldNo - 130;
          targets[3, t].PlayerOnField = 0;
          targets[3, t].PlayerOnMove = 4;
          targets[3, t].PlayerOnMoveValue = Value;
        }
      }
      return;
    }
    ///<summary>
    ///Set a new stone on the start field, throw other if needed
    ///</summary>
    ///<remarks>
    ///set is done as long a stone is in home
    ///</remarks>
    private void SetNewPlayerStone(int Player)
    {
      if ((InHome[Player - 1] > 0) && (fields[StartPoint[Player - 1]].PlayerOnField != Player))
      {
        InHome[Player - 1]--;
        if (fields[StartPoint[Player - 1]].PlayerOnField != 0)
        {
          OnRenderSound("punch.wav");
          Thread.Sleep(500);
          SetFieldReturn(StartPoint[Player - 1]); // throw other
        }
        fields[StartPoint[Player - 1]].PlayerOnField = Player;
        OnRenderSound("new.wav");
      }
      return;
    }
    ///<summary>
    ///Check if there is a move possibe : stone on one field or stone in target and space in front
    ///</summary>
    ///<remarks>
    ///returns true if a move is possible, then 1x dice else 3x dice
    ///</remarks>
    private bool CheckAnyMovePossible(int Player)
    {
      for (int i = 0; i < fields.Length; i++)
      {   // if a stone on a field
        if (fields[i].PlayerOnField == Player) return true;
      }
      // if a stone in target and no one in front
      if ((targets[Player - 1, 0].PlayerOnField == Player) &&
         ((targets[Player - 1, 1].PlayerOnField != Player) ||
          (targets[Player - 1, 2].PlayerOnField != Player) ||
          (targets[Player - 1, 3].PlayerOnField != Player))) return true;
      if ((targets[Player - 1, 1].PlayerOnField == Player) &&
         ((targets[Player - 1, 2].PlayerOnField != Player) ||
          (targets[Player - 1, 3].PlayerOnField != Player))) return true;
      if ((targets[Player - 1, 2].PlayerOnField == Player) &&
          (targets[Player - 1, 3].PlayerOnField != Player)) return true;
      return false;
    }
    ///<summary>
    ///Check if the start field is not occupied by own stone
    ///</summary>
    ///<remarks>
    ///returns true if not the own stone is on the field
    ///</remarks>
    private bool CheckNewStonePossible(int Player)
    {
      if (InHome[Player - 1] == 0) return false;
      if (fields[StartPoint[Player - 1]].PlayerOnField != Player) return true;
      return false;
    }
    ///<summary>
    /// check if a possible moves is there
    ///</summary>
    private bool GetMovePossible()
    {
      int[,] x = GetPossibleMoves(ActualPlayer, diceValue);
      if (x[0, 1] != 0) return true;
      return false;
    }
    ///<summary>
    /// get all possible moves from a player
    ///</summary>
    ///<remarks>
    ///returns the possible moves sorted by strength
    ///</remarks>
    private int[,] GetPossibleMoves(int Player, int DiceValue)
    {
      // check which moves are possible and get value for move
      int[,] ret = new int[10, 2]; // 4 stones, 4 targets, 1 start pos , 1 spare
      int cnt = 0;

      // high prio reset start pos
      if (fields[StartPoint[Player - 1]].PlayerOnField == Player)
      {   // check if not occupied by own one
        if (fields[StartPoint[Player - 1] + DiceValue].PlayerOnField != Player)
        {
          ret[cnt, 0] = StartPoint[Player - 1];
          ret[cnt, 1] = 8;
          cnt++;
          if (InHome[Player - 1] > 0) return ret; // need to set free the startpoint if still someone in home!
        }
      }

      // check in targets
      if ((targets[Player - 1, 2].PlayerOnField != 0) &&
          (targets[Player - 1, 3].PlayerOnField == 0) &&
          (DiceValue == 1))
      {
        ret[cnt, 0] = 102 + ((Player - 1) * 10);
        ret[cnt, 1] = 5;
        cnt++;
      }
      if ((targets[Player - 1, 1].PlayerOnField != 0) &&
         (
         ((targets[Player - 1, 2].PlayerOnField == 0) && (DiceValue == 1)) ||
         ((targets[Player - 1, 2].PlayerOnField == 0) && (targets[Player - 1, 3].PlayerOnField == 0) && (DiceValue == 2))))
      {
        ret[cnt, 0] = 101 + ((Player - 1) * 10);
        ret[cnt, 1] = 4;
        cnt++;
      }

      if ((targets[Player - 1, 0].PlayerOnField != 0) &&
         (
         ((targets[Player - 1, 1].PlayerOnField == 0) && (DiceValue == 1)) ||
         ((targets[Player - 1, 1].PlayerOnField == 0) && (targets[Player - 1, 2].PlayerOnField == 0) && (DiceValue == 2)) ||
         ((targets[Player - 1, 1].PlayerOnField == 0) && (targets[Player - 1, 2].PlayerOnField == 0) & (targets[Player - 1, 3].PlayerOnField == 0) && (DiceValue == 3))))
      {
        ret[cnt, 0] = 100 + ((Player - 1) * 10);
        ret[cnt, 1] = 3;
        cnt++;
      }


      int t = 0;
      int k = PointToHome[Player - 1]; // use different start depending on player no

      Random r = new Random(); // put some random to the move

      for (int c = 0; c < 40; c++)
      {

        if (fields[k].PlayerOnField == Player)
        {

          // if in  area in front of target
          if (k > (PointToHome[Player - 1] - 6) && (k <= PointToHome[Player - 1]))
          {
            t = k + DiceValue;

            if (t <= PointToHome[Player - 1]) // not reached yet
            {
              ret[cnt, 0] = k;
              ret[cnt, 1] = 3;
              cnt++;
            }
            else
            {
              t = t - PointToHome[Player - 1];
              if (t <= 4) // only four fields
              {
                bool good = true;
                for (int j = 0; j < t; j++)
                {   // check all fields possible
                  if (targets[Player - 1, j].PlayerOnField != 0) good = false;
                }
                if (good)
                {
                  ret[cnt, 0] = k;
                  ret[cnt, 1] = 3;
                  cnt++;
                }
              }
            }
          }
          else
          {   // on play fields
            t = k + DiceValue;
            if (t > 39) t = t - 40;
            if (fields[t].PlayerOnField == 0)
            {

              int v = r.Next(2) + 1;

              ret[cnt, 0] = k;
              ret[cnt, 1] = v;
              cnt++;
            }
            else
            {
              if ((fields[t].PlayerOnField != Player) && (fields[t].PlayerOnField != 0))
              {
                ret[cnt, 0] = k;
                ret[cnt, 1] = 4; // twrow is higher
                cnt++;
              }
            }
          }
        }

        // check if on round arround
        k--;
        if (k == -1) k = 39;

      }

      // get best move to top
      for (int i = 1; i < ret.GetUpperBound(0); i++)
      {
        if (ret[i, 1] > ret[0, 1])
        {
          int a = ret[0, 0];
          int b = ret[0, 1];
          ret[0, 0] = ret[i, 0];
          ret[0, 1] = ret[i, 1];
          ret[i, 0] = a;
          ret[i, 1] = b;

        }
      }


      return ret;
    }

    // public methods
    public void NewGame()
    {
      for (int i = 0; i < 4; i++)
      {
        InHome[i] = 4;
      }
      fields = new fieldDef[40];
      targets = new fieldDef[4, 4];

      actualPlayer = 1;
      actualTries = 3;

      diceOn = false;
      setStone = false;

      gameOver = false;

      //fields[39].PlayerOnField = 3;
      //fields[0].PlayerOnField = 1;
      //actualPlayer = 3;
      //ActualTries = 1;
    }
    public void Dice()
    {
      if (GetWhoWin != 0) gameOver = true;
      if ((!AnimateIsOn) && (actualTries > 0) && (!setStone) && (!gameOver))
      {
        OnRenderSound("dice.snd");
        diceOn = true;
        actualTries--;
      }
      if ((!AnimateIsOn) && (actualTries == 0) && (!setStone) && (!gameOver))
      {
        NextPlayer();
      }
    }
    public void SetDice(int Stone)
    {   // wait for animation

      if ((!AnimateIsOn) && (setStone) && (!gameOver))
      {
        if (diceValue != 6) actualTries = 0; // no more tries

        if (Stone == 0)
        {
          // this is a KI

          setStone = false;

          int[,] f = GetPossibleMoves(actualPlayer, diceValue);

          // a 6 has been diced
          if (diceValue == 6)
          {
            // check there a stones left
            if (GetInHome(actualPlayer) > 0)
            {
              // check if a new stone can be set
              if (CheckNewStonePossible(actualPlayer)) SetNewPlayerStone(actualPlayer);
              // cant set a new one use best move
              else if (f[0, 1] != 0) SetFieldOnMove(f[0, 0], diceValue);
            }
            // if no stones left use best move
            else if (f[0, 1] != 0) SetFieldOnMove(f[0, 0], diceValue);
          }
          // a 1-5 has been diced, try best move
          else
            if (f[0, 1] != 0) SetFieldOnMove(f[0, 0], diceValue);
        }
        else
        {
          if (Stone < 5)
          {
            int[,] ply = GetPlayerMoves(actualPlayer);
            int[,] possible = GetPossibleMoves(actualPlayer, DiceValue);

            for (int i = 0; i < possible.GetUpperBound(0); i++)
            {
              if ((possible[i, 0] == ply[Stone - 1, 0]) && (possible[i, 1] != 0) && (ply[Stone - 1, 1] != 0))
              {
                SetFieldOnMove(ply[Stone - 1, 0], diceValue);
                setStone = false;
                break;
              }
            }
          }
        }
      }
    }
    public void NextPlayer()
    {   // wait for animation
      if (!AnimateIsOn)
      {
        //bool changed = false;
        int iStart = 0;
        if (actualPlayer == 4)
          iStart = 0;
        else
          iStart = actualPlayer;

        while (true)
        {
          if (Players.playersType[iStart] == 1 || Players.playersType[iStart] == 2)
          {
            actualPlayer = iStart + 1;
            break;
          }
          iStart++;
          if (iStart == 4) iStart = 0;
        }

        /*
        actualPlayer++;
        if ((actualMode == 2) && ((actualPlayer == 2) || (actualPlayer == 4))) actualPlayer++; // two player game
        if (actualPlayer > 4) actualPlayer = 1;
        */
        // set one or three tries
        if (CheckAnyMovePossible(actualPlayer))
          actualTries = 1;
        else
          actualTries = 3;
      }
    }

    // check if animations is on and who wins
    public int GetWhoWin
    {
      get
      {
        for (int i = 0; i < 4; i++)
        {
          if (
              (targets[i, 0].PlayerOnField != 0) &&
              (targets[i, 1].PlayerOnField != 0) &&
              (targets[i, 2].PlayerOnField != 0) &&
              (targets[i, 3].PlayerOnField != 0))
          {
            return i + 1;
          }
        }
        return 0;
      }
    }
    public bool AnimateIsOn
    {
      get
      {

        if (diceOn) return true;

        for (int i = 0; i < fields.Length; i++)
        {
          if (fields[i].PlayerOnMove != 0) return true;
          if (fields[i].PlayerOnReturn != 0) return true;
        }
        for (int i = 0; i < 4; i++)
        {
          for (int j = 0; j < 4; j++)
          {
            if (targets[i, j].PlayerOnMove != 0) return true;
          }
        }
        return false;
      }
    }

    ///<summary>
    ///Render the sounds to the mp
    ///</summary>
    ///<remarks>
    ///could be done also on other ways
    ///</remarks>
    private void OnRenderSound(string strFilePath)
    {
      if (_sound)
      {
        MediaPortal.Util.Utils.PlaySound(strFilePath, false, true);
        Thread.Sleep(100);
      }
    }
    ///<summary>
    ///Switch on the sound on the fly
    ///</summary>
    ///<remarks>
    ///trigert by a button in the mp
    ///</remarks>
    private bool _sound = true;
    public bool Sound
    {
      get { return _sound; }
      set { _sound = value; }
    }

    // public properties
    public int ActualPlayer
    {
      get { return actualPlayer; }
      set { actualPlayer = value; }
    }
    public int ActualTries
    {
      get { return actualTries; }
      set { actualTries = value; }
    }
    public int ActualMode
    {
      get { return actualMode; }
      set { actualMode = value; }
    }

    public bool SetStone
    {
      get { return ((!AnimateIsOn) && setStone); }
    }
    public int DiceValue
    {
      get { return diceValue; }
      set { diceValue = value; }
    }
  }
}
