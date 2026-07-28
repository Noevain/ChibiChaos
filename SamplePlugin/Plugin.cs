using Dalamud.Bindings.ImGui;
using Dalamud.Plugin;
using Dalamud.Game.ClientState.Objects.Types;
using Character = Dalamud.Game.ClientState.Objects.Types.ICharacter;
using CharacterStruct = FFXIVClientStructs.FFXIV.Client.Game.Character.Character;
using GameObjectStruct = FFXIVClientStructs.FFXIV.Client.Game.Object.GameObject;
using Dalamud.Game.Command;
using System.Threading.Tasks;
using System.Numerics;
using System.Diagnostics;
using System;
using System.Collections.Generic;
using FFXIVClientStructs.FFXIV.Client.Game.Character;
using Dalamud.Interface.Textures;
using Dalamud.Interface.Textures.TextureWraps;

namespace ChibiChaos
{

    public sealed class Plugin : IDalamudPlugin
    {

        public string Name => "ChibiChaos";

        private Service _svc = null;
        private bool _lookingForOmega = false;
        internal Config _cfg = new Config();
        private float _adjusterX = 0.0f;
        private Dictionary<int, ISharedImmediateTexture> _textures = new Dictionary<int, ISharedImmediateTexture>();

        public Plugin(IDalamudPluginInterface pluginInterface)
        {
            _svc = pluginInterface.Create<Service>();
            LoadTextures();
            _svc.pi.UiBuilder.Draw += DrawConfigUI;
            _svc.pi.UiBuilder.OpenMainUi += OpenConfigUI;
            _svc.pi.UiBuilder.OpenConfigUi += OpenConfigUI;
            _svc.cm.AddHandler("/chibichaos", new CommandInfo(OnCommand)
            {
                HelpMessage = "Open Chibi Chaos/Exdeath configuration"
            });
            _cfg = _svc.pi.GetPluginConfig() as Config ?? new Config();            
            _svc.cs.TerritoryChanged += _cs_TerritoryChanged;
            _cs_TerritoryChanged(_svc.cs.TerritoryType);
        }

        private void _cs_TerritoryChanged(uint e)
        {
            _svc.lo.Debug("Territory changed to " + e.ToString());
            if (e == 798 || e == 1363)
            {
                _svc.lo.Debug("We're in correct zone, start looking");
                StartLooking();
            }
            else
            {
                _svc.lo.Debug("Not in correct zone, stop looking");
                StopLooking();
            }
        }

        public void Dispose()
        {
            StopLooking();
            SaveConfig();
            _svc.pi.UiBuilder.Draw -= DrawConfigUI;
            _svc.pi.UiBuilder.OpenConfigUi -= OpenConfigUI;
            _svc.pi.UiBuilder.OpenMainUi -= OpenConfigUI;
            UnloadTextures();
        }

        private void LoadTextures()
        {
            _textures[1] = GetTexture(5);
        }

        private void UnloadTextures()
        {
            _textures.Clear();
        }

        internal ISharedImmediateTexture GetTexture(uint id)
        {
            return _svc.tp.GetFromGameIcon(new GameIconLookup() { IconId = id });
        }

        private void OnCommand(string command, string args)
        {
            OpenConfigUI();
        }

        public void SaveConfig()
        {
            _svc.lo.Debug("Saving config");
            _svc.pi.SavePluginConfig(_cfg);
        }

        private void LookForOmega()
        {
            ManipulateOmegaChan();
        }

        private void OpenConfigUI()
        {
            _cfg.Opened = true;
        }

        private void StartLooking()
        {
            lock (this)
            {
                if (_lookingForOmega == false)
                {
                    _svc.pi.UiBuilder.Draw += LookForOmega;
                    _lookingForOmega = true;
                }
            }
        }

        private void StopLooking()
        {
            lock (this)
            {
                if (_lookingForOmega == true)
                {
                    _svc.pi.UiBuilder.Draw -= LookForOmega;
                    _lookingForOmega = false;
                }
            }
        }
        //_cs_TerritoryChanged is 1363
        //Chaos 5010 | Exdeath 326
        //d.Health == 37552669 both seem to have the same hp??
        private unsafe void ManipulateOmegaChan()
        {
            foreach (IGameObject go in _svc.ot) 
            {
                if (go is Character) 
                {
                    Character bc = (Character)go;                    
                    CharacterStruct* bcs = (CharacterStruct*)bc.Address;
                    CharacterData cd = bcs->CharacterData;
                    if (
                        // alphascape version for testing(09S only)
                        (bcs->ModelContainer.ModelCharaId == 2377 && _cfg.ApplyOnP1 == true)
                        ||
                        // chaos
                        (bcs->ModelContainer.ModelCharaId == 5010 && _cfg.ApplyOnP1 == true)
                    )
                    {
                        GameObjectStruct *gos = (GameObjectStruct*)go.Address;
                        float scale;
                        scale = _cfg.ScaleP1;

                        cd.ModelScale = scale;
                        gos->Scale = scale;
                        return;
                    }
                }
            }
        }

        private void DrawConfigUI()
        {
            if (_cfg.Opened == false)
            {
                return;
            }
            ImGui.PushStyleColor(ImGuiCol.TitleBgActive, new Vector4(0.496f, 0.058f, 0.323f, 1.0f));
            ImGui.PushStyleColor(ImGuiCol.TabActive, new Vector4(0.496f, 0.058f, 0.323f, 1.0f));
            ImGui.PushStyleColor(ImGuiCol.TabHovered, new Vector4(0.4f, 0.4f, 0.4f, 1.0f));
            ImGui.SetNextWindowSize(new Vector2(300, 500), ImGuiCond.FirstUseEver);
            bool open = true;
            if (ImGui.Begin(Name, ref open, ImGuiWindowFlags.NoCollapse) == false)
            {
                ImGui.End();
                ImGui.PopStyleColor(3);
                return;
            }
            if (open == false)
            {
                _cfg.Opened = false;
                ImGui.End();
                ImGui.PopStyleColor(3);
                return;
            }
            ImGuiStylePtr style = ImGui.GetStyle();
            Vector2 fsz = ImGui.GetContentRegionAvail();
            fsz.Y -= ImGui.GetTextLineHeight() + (style.ItemSpacing.Y * 2) + style.WindowPadding.Y;
            ImGui.BeginChild("ChaosExDeathFrame", fsz);
            Vector2 cps = ImGui.GetCursorPos();
            IDalamudTextureWrap tx = _textures[1].GetWrapOrEmpty();            
            ImGui.Image(tx.Handle, new Vector2(tx.Width / 2, tx.Height / 2));
            Vector2 cpsa = ImGui.GetCursorPos();
            ImGui.SetCursorPos(new Vector2(cps.X + (tx.Width / 2) + 10, cps.Y));
            ImGui.TextWrapped("Please be aware that changes are not applied in real time, they apply after zoning in or wiping.");
            Vector2 cps2 = ImGui.GetCursorPos();
            ImGui.SetCursorPos(new Vector2(cpsa.X, Math.Max(cpsa.Y, cps2.Y)));
            ImGui.Separator();
            bool applyP1 = _cfg.ApplyOnP1;
            if (ImGui.Checkbox("Apply to Chaos", ref applyP1) == true)
            {
                _cfg.ApplyOnP1 = applyP1;
            }
            if (applyP1 == false)
            {
                ImGui.BeginDisabled();
            }
            float scaleP1 = _cfg.ScaleP1;
            Vector2 sz = ImGui.GetContentRegionAvail();
            ImGui.PushItemWidth(sz.X);
            ImGui.Text(Environment.NewLine + "P1 scale:");            
            if (ImGui.SliderFloat("##P1 scale", ref scaleP1, 0.1f, 1.0f, ((int)Math.Floor(scaleP1 * 100.0f)).ToString() + " %%") == true)
            {
                _cfg.ScaleP1 = scaleP1;
            }
            if (applyP1 == false)
            {
                ImGui.EndDisabled();
            }
            ImGui.Separator();
            ImGui.EndChild();
            ImGui.Separator();
            Vector2 fp = ImGui.GetCursorPos();
            ImGui.SetCursorPos(new Vector2(_adjusterX, fp.Y));
            ImGui.PushStyleColor(ImGuiCol.Button, new Vector4(0.496f, 0.058f, 0.323f, 1.0f));
            ImGui.PushStyleColor(ImGuiCol.ButtonActive, new Vector4(0.496f, 0.058f, 0.323f, 1.0f));
            ImGui.PushStyleColor(ImGuiCol.ButtonHovered, new Vector4(0.4f, 0.4f, 0.4f, 1.0f));
            if (ImGui.Button("GitHub") == true)
            {
                Task tsk = new Task(() =>
                {
                    Process p = new Process();
                    p.StartInfo.UseShellExecute = true;
                    p.StartInfo.FileName = @"https://github.com/Noevain/Chibi-Chaos";
                    p.Start();
                });
                tsk.Start();
            }
            ImGui.SameLine();
            _adjusterX += ImGui.GetContentRegionAvail().X;
            ImGui.PopStyleColor(3);
            ImGui.End();
            ImGui.PopStyleColor(3);
        }

    }
}
