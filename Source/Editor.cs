using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

namespace Angelus.SwitchSound {
    internal sealed class SettingsForm : Form {
        public Settings Result { get; private set; }
        AudioState state;
        readonly DataGridView table;
        readonly Label summary, countLabel;
        readonly Button edit,delete;
        readonly List<Image> rowImages=new List<Image>();

        public SettingsForm(Settings settings,AudioState initial) {
            Result=settings.Copy(); state=initial;
            Text="Angelus SwitchSound — Profils audio";
            Font=new Font("Segoe UI",10); Icon=Assets.Get("default");
            StartPosition=FormStartPosition.CenterScreen;
            Size=new Size(960,570); MinimumSize=new Size(800,475);
            AutoScaleMode=AutoScaleMode.Font;
            BackColor=Theme.Bg; ForeColor=Theme.Text;

            TableLayoutPanel root=new TableLayoutPanel { Dock=DockStyle.Fill,Padding=new Padding(22),ColumnCount=1,RowCount=4 };
            root.RowStyles.Add(new RowStyle(SizeType.Absolute,63));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute,64));
            root.RowStyles.Add(new RowStyle(SizeType.Percent,100));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute,56));
            Controls.Add(root);

            TableLayoutPanel heading=new TableLayoutPanel { Dock=DockStyle.Fill,ColumnCount=2,RowCount=1 };
            heading.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100)); heading.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,150));
            Label title=Theme.Label("Profils audio",false); title.Font=new Font("Segoe UI Semibold",23);
            countLabel=Theme.Label("",true); countLabel.TextAlign=ContentAlignment.MiddleRight;
            heading.Controls.Add(title,0,0); heading.Controls.Add(countLabel,1,0); root.Controls.Add(heading,0,0);

            Panel summaryPanel=new Panel { Dock=DockStyle.Fill,BackColor=Theme.Surface,Padding=new Padding(14,6,14,6),Margin=new Padding(0,0,0,12) };
            summary=Theme.Label("",false); summary.AutoEllipsis=true;
            summaryPanel.Controls.Add(summary); root.Controls.Add(summaryPanel,0,1);

            table=new DataGridView { Dock=DockStyle.Fill,ReadOnly=true,AllowUserToAddRows=false,AllowUserToDeleteRows=false,
                AllowUserToResizeRows=false,RowHeadersVisible=false,MultiSelect=false,SelectionMode=DataGridViewSelectionMode.FullRowSelect,
                BackgroundColor=Theme.Surface,BorderStyle=BorderStyle.None,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,
                EnableHeadersVisualStyles=false,ColumnHeadersHeight=37,ColumnHeadersHeightSizeMode=DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
                CellBorderStyle=DataGridViewCellBorderStyle.SingleHorizontal,ColumnHeadersBorderStyle=DataGridViewHeaderBorderStyle.None,GridColor=Theme.Border };
            table.ColumnHeadersDefaultCellStyle.BackColor=Theme.Surface2;
            table.ColumnHeadersDefaultCellStyle.ForeColor=Theme.Muted;
            table.ColumnHeadersDefaultCellStyle.SelectionBackColor=Theme.Surface2;
            table.ColumnHeadersDefaultCellStyle.Font=new Font("Segoe UI Semibold",9);
            table.DefaultCellStyle.BackColor=Theme.Surface;
            table.DefaultCellStyle.ForeColor=Theme.Text;
            table.DefaultCellStyle.SelectionBackColor=Theme.Selected;
            table.DefaultCellStyle.SelectionForeColor=Theme.Text;
            table.DefaultCellStyle.Padding=new Padding(5,0,5,0);
            table.AlternatingRowsDefaultCellStyle.BackColor=Color.FromArgb(34,43,59);
            table.RowTemplate.Height=52;
            table.Columns.Add(new DataGridViewImageColumn { HeaderText="",Width=53,AutoSizeMode=DataGridViewAutoSizeColumnMode.None,ImageLayout=DataGridViewImageCellLayout.Normal,SortMode=DataGridViewColumnSortMode.NotSortable });
            table.Columns.Add(Col("Profil",112));
            table.Columns.Add(Col("Sortie",145));
            table.Columns.Add(Col("Microphone",132));
            table.Columns.Add(Col("Raccourci",92));
            table.Columns.Add(Col("État",65));
            root.Controls.Add(table,0,2);

            Panel buttons=new Panel { Dock=DockStyle.Fill };
            FlowLayoutPanel left=new FlowLayoutPanel { Dock=DockStyle.Left,AutoSize=true,WrapContents=false,Padding=new Padding(0,10,0,0) };
            left.Controls.Add(ButtonFor("+ Ajouter",()=>Edit(-1),false));
            edit=ButtonFor("Modifier",()=>Edit(Index),false); delete=ButtonFor("Supprimer",Delete,false);
            left.Controls.Add(edit); left.Controls.Add(delete); left.Controls.Add(ButtonFor("Actualiser",RefreshDevices,false));
            FlowLayoutPanel right=new FlowLayoutPanel { Dock=DockStyle.Right,AutoSize=true,WrapContents=false,Padding=new Padding(0,10,0,0) };
            Button cancel=ButtonFor("Annuler",()=>{ DialogResult=DialogResult.Cancel; Close(); },false);
            Button save=ButtonFor("Enregistrer",()=>{ DialogResult=DialogResult.OK; Close(); },true);
            right.Controls.Add(cancel); right.Controls.Add(save);
            buttons.Controls.Add(left); buttons.Controls.Add(right); root.Controls.Add(buttons,0,3);
            CancelButton=cancel;
            table.SelectionChanged+=(s,e)=>UpdateButtons();
            table.CellDoubleClick+=(s,e)=>{ if(e.RowIndex>=0) Edit(e.RowIndex); };
            Fill(-1);
        }
        static DataGridViewTextBoxColumn Col(string title,float weight) { return new DataGridViewTextBoxColumn { HeaderText=title,FillWeight=weight,SortMode=DataGridViewColumnSortMode.NotSortable }; }
        static Button ButtonFor(string text,Action action,bool primary) {
            Button b=Theme.Button(text,primary); b.Click+=(s,e)=>action(); return b;
        }
        int Index { get { return table.SelectedRows.Count==0?-1:table.SelectedRows[0].Index; } }
        void UpdateButtons() { edit.Enabled=delete.Enabled=Index>=0; }
        void Fill(int index) {
            countLabel.Text=Result.Profiles.Count+" profil"+(Result.Profiles.Count==1?"":"s");
            summary.Text="Sortie actuelle : "+state.Name(0,1)+"\nMicro actuel : "+state.Name(1,1);
            table.Rows.Clear(); foreach(Image im in rowImages) im.Dispose(); rowImages.Clear();
            foreach(Profile p in Result.Profiles) {
                Device o=state.Resolve(p.Output,0),i=state.Resolve(p.Input,1);
                bool active=state.Matches(p);
                Image image=IconArt.ForProfile(p,32); rowImages.Add(image);
                int n=table.Rows.Add(image,p.Name,o==null?p.Output.ToString():o.Name,i==null?p.Input.ToString():i.Name,
                    String.IsNullOrEmpty(p.Hotkey)?"—":p.Hotkey,active?"Actif":o==null||i==null?"Indispo.":"Prêt");
                DataGridViewRow row=table.Rows[n];
                for(int c=1;c<row.Cells.Count;c++) row.Cells[c].ToolTipText=Convert.ToString(row.Cells[c].Value);
                if(active) row.Cells[5].Style.ForeColor=Theme.Success;
                else if(o==null||i==null) row.Cells[5].Style.ForeColor=Theme.Warning;
            }
            table.ClearSelection();
            if(index>=0&&index<table.Rows.Count) table.Rows[index].Selected=true;
            UpdateButtons();
        }
        void RefreshDevices() {
            try { int index=Index; state=Audio.Read(); Fill(index); }
            catch(Exception ex) { Log.Error("Éditeur de profils",ex); MessageBox.Show(this,ex.Message,"Lecture audio",MessageBoxButtons.OK,MessageBoxIcon.Error); }
        }
        void Edit(int index) {
            try {
                state=Audio.Read();
                Profile p=index<0?null:Result.Profiles[index];
                using(ProfileForm dialog=new ProfileForm(p,state,Result.Profiles.Where((q,n)=>n!=index).ToList())) {
                    if(dialog.ShowDialog(this)!=DialogResult.OK) return;
                    if(index<0) { Result.Profiles.Add(dialog.Result); index=Result.Profiles.Count-1; }
                    else Result.Profiles[index]=dialog.Result;
                    Fill(index);
                }
            } catch(Exception ex) { Log.Error("Éditeur de profils",ex); MessageBox.Show(this,ex.Message,"Lecture audio",MessageBoxButtons.OK,MessageBoxIcon.Error); }
        }
        void Delete() {
            int index=Index; if(index<0) return;
            if(MessageBox.Show(this,"Supprimer le profil « "+Result.Profiles[index].Name+" » ?","Supprimer",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes) return;
            Result.Profiles.RemoveAt(index); Fill(Math.Min(index,Result.Profiles.Count-1));
        }
        protected override void Dispose(bool disposing) {
            if(disposing) { foreach(Image im in rowImages) im.Dispose(); rowImages.Clear(); }
            base.Dispose(disposing);
        }
    }

    internal sealed class DeviceChoice {
        public Selector Selector;
        public string Text;
        public override string ToString() { return Text; }
    }

    internal sealed class ProfileForm : Form {
        public Profile Result { get; private set; }
        readonly TextBox name,hotkey;
        readonly ComboBox output,input;
        readonly List<Profile> others;
        readonly List<Button> iconButtons=new List<Button>();
        readonly List<Button> colorButtons=new List<Button>();
        readonly ToolTip tips=new ToolTip();
        readonly PictureBox preview;
        readonly Label previewText;
        string selectedIcon;
        Color selectedColor;
        bool customColor;

        public ProfileForm(Profile original,AudioState state,List<Profile> otherProfiles) {
            others=otherProfiles;
            selectedIcon=IconArt.Key(original==null?null:original.Icon);
            customColor=original!=null&&!String.IsNullOrEmpty(original.IconColor);
            selectedColor=IconArt.ColorFor(original);
            Text=original==null?"Nouveau profil":"Modifier le profil";
            Font=new Font("Segoe UI",10); Icon=Assets.Get("default");
            StartPosition=FormStartPosition.CenterParent; FormBorderStyle=FormBorderStyle.FixedDialog;
            MaximizeBox=false; MinimizeBox=false; ShowInTaskbar=false;
            AutoScaleMode=AutoScaleMode.Font; ClientSize=new Size(840,610);
            BackColor=Theme.Bg; ForeColor=Theme.Text;

            TableLayoutPanel root=new TableLayoutPanel { Dock=DockStyle.Fill,Padding=new Padding(20),ColumnCount=1,RowCount=3 };
            root.RowStyles.Add(new RowStyle(SizeType.Absolute,53)); root.RowStyles.Add(new RowStyle(SizeType.Percent,100)); root.RowStyles.Add(new RowStyle(SizeType.Absolute,47));
            Controls.Add(root);
            Label title=Theme.Label(original==null?"Nouveau profil":"Modifier le profil",false); title.Font=new Font("Segoe UI Semibold",21);
            root.Controls.Add(title,0,0);
            TableLayoutPanel body=new TableLayoutPanel { Dock=DockStyle.Fill,ColumnCount=2,RowCount=1,Margin=new Padding(0,0,0,10) };
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,53)); body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,47));
            root.Controls.Add(body,0,1);

            TableLayoutPanel left=new TableLayoutPanel { Dock=DockStyle.Fill,BackColor=Theme.Surface,Padding=new Padding(14),ColumnCount=1,RowCount=11,Margin=new Padding(0,0,8,0) };
            int[] heights={34,25,36,25,40,25,40,25,79,56};
            foreach(int h in heights) left.RowStyles.Add(new RowStyle(SizeType.Absolute,h));
            left.RowStyles.Add(new RowStyle(SizeType.Percent,100));
            body.Controls.Add(left,0,0);
            Label devicesTitle=Theme.Label("Périphériques et raccourci",false); devicesTitle.Font=new Font("Segoe UI Semibold",13);
            left.Controls.Add(devicesTitle,0,0);
            name=Theme.TextField(original==null?"":original.Name); name.MaxLength=60;
            output=Theme.Drop(); input=Theme.Drop();
            Populate(output,state,0,original==null?null:original.Output);
            Populate(input,state,1,original==null?null:original.Input);
            Field(left,1,"Nom du profil",name); Field(left,3,"Sortie audio",output); Field(left,5,"Microphone",input);
            hotkey=Theme.TextField(original==null?"":original.Hotkey);
            TableLayoutPanel shortcuts=new TableLayoutPanel { Dock=DockStyle.Fill,BackColor=Theme.Surface,ColumnCount=2,RowCount=2,Margin=new Padding(0) };
            shortcuts.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50)); shortcuts.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));
            shortcuts.RowStyles.Add(new RowStyle(SizeType.Absolute,32)); shortcuts.RowStyles.Add(new RowStyle(SizeType.Percent,100));
            Button capture=new ShortcutActionButton("Capturer");
            Button clear=new ShortcutActionButton("Effacer");
            tips.SetToolTip(capture,"Appuyez sur la combinaison de touches souhaitée");
            tips.SetToolTip(clear,"Supprimer le raccourci de ce profil");
            capture.Click+=(s,e)=>{ using(CaptureForm dialog=new CaptureForm()) if(dialog.ShowDialog(this)==DialogResult.OK) hotkey.Text=dialog.Shortcut; };
            clear.Click+=(s,e)=>hotkey.Clear();
            shortcuts.Controls.Add(hotkey,0,0); shortcuts.SetColumnSpan(hotkey,2);
            shortcuts.Controls.Add(capture,0,1); shortcuts.Controls.Add(clear,1,1);
            Field(left,7,"Raccourci global (facultatif)",shortcuts);
            Label hint=Theme.Label("Ex. Ctrl+Alt+H ou Ctrl+Maj+F9. Les raccourcis réservés par Windows peuvent être refusés.",true); hint.AutoEllipsis=false;
            left.Controls.Add(hint,0,9);

            TableLayoutPanel right=new TableLayoutPanel { Dock=DockStyle.Fill,BackColor=Theme.Surface,Padding=new Padding(13),ColumnCount=1,RowCount=7,Margin=new Padding(8,0,0,0) };
            foreach(int h in new[]{30,76,23,144,23,67,40}) right.RowStyles.Add(new RowStyle(SizeType.Absolute,h));
            body.Controls.Add(right,1,0);
            Label appearance=Theme.Label("Apparence",false); appearance.Font=new Font("Segoe UI Semibold",13);
            right.Controls.Add(appearance,0,0);
            TableLayoutPanel sample=new TableLayoutPanel { Dock=DockStyle.Fill,BackColor=Theme.Surface2,ColumnCount=2,RowCount=1,Padding=new Padding(5) };
            sample.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,70)); sample.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            preview=new PictureBox { Dock=DockStyle.Fill,SizeMode=PictureBoxSizeMode.CenterImage };
            previewText=Theme.Label("",false);
            sample.Controls.Add(preview,0,0); sample.Controls.Add(previewText,1,0); right.Controls.Add(sample,0,1);
            right.Controls.Add(Theme.Label("Forme de l’icône",true),0,2);
            TableLayoutPanel shapes=new TableLayoutPanel { Dock=DockStyle.Fill,ColumnCount=4,RowCount=3,Margin=new Padding(0) };
            for(int i=0;i<4;i++) shapes.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,25));
            for(int i=0;i<3;i++) shapes.RowStyles.Add(new RowStyle(SizeType.Percent,100f/3));
            for(int i=0;i<IconArt.Keys.Length;i++) {
                int n=i; Button b=IconButton();
                b.AccessibleName=IconArt.Labels[i]; tips.SetToolTip(b,IconArt.Labels[i]);
                b.Click+=(s,e)=>{ selectedIcon=IconArt.Keys[n]; if(!customColor) selectedColor=IconArt.DefaultColor(selectedIcon); UpdateAppearance(); };
                iconButtons.Add(b); shapes.Controls.Add(b,i%4,i/4);
            }
            right.Controls.Add(shapes,0,3);
            right.Controls.Add(Theme.Label("Couleur de l’icône",true),0,4);
            TableLayoutPanel palette=new TableLayoutPanel { Dock=DockStyle.Fill,ColumnCount=6,RowCount=2,Margin=new Padding(0) };
            for(int i=0;i<6;i++) palette.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100f/6));
            for(int i=0;i<2;i++) palette.RowStyles.Add(new RowStyle(SizeType.Percent,50));
            for(int i=0;i<IconArt.Palette.Length;i++) {
                string hex=IconArt.Palette[i]; Color c=IconArt.ParseColor(hex,"default");
                Button b=IconButton(); b.BackColor=c; b.FlatAppearance.MouseOverBackColor=c; b.FlatAppearance.MouseDownBackColor=c;
                b.AccessibleName="Couleur "+hex; tips.SetToolTip(b,hex); b.Click+=(s,e)=>{ selectedColor=c; customColor=true; UpdateAppearance(); };
                colorButtons.Add(b); palette.Controls.Add(b,i%6,i/6);
            }
            right.Controls.Add(palette,0,5);
            FlowLayoutPanel colorActions=new FlowLayoutPanel { Dock=DockStyle.Fill,WrapContents=false,Margin=new Padding(0) };
            Button custom=Theme.Button("Personnalisée…",false); custom.Click+=(s,e)=>{ using(ColorDialog d=new ColorDialog { Color=selectedColor,FullOpen=true,AnyColor=true }) if(d.ShowDialog(this)==DialogResult.OK) { selectedColor=d.Color; customColor=true; UpdateAppearance(); } };
            Button reset=Theme.Button("Par défaut",false); reset.Click+=(s,e)=>{ customColor=false; selectedColor=IconArt.DefaultColor(selectedIcon); UpdateAppearance(); };
            colorActions.Controls.Add(custom); colorActions.Controls.Add(reset); right.Controls.Add(colorActions,0,6);

            FlowLayoutPanel buttons=new FlowLayoutPanel { Dock=DockStyle.Fill,FlowDirection=FlowDirection.RightToLeft,WrapContents=false };
            Button ok=Theme.Button("Valider",true); ok.Width=112; ok.Click+=(s,e)=>ValidateProfile();
            Button cancel=Theme.Button("Annuler",false); cancel.DialogResult=DialogResult.Cancel;
            buttons.Controls.Add(ok); buttons.Controls.Add(cancel); root.Controls.Add(buttons,0,2);
            AcceptButton=ok; CancelButton=cancel;
            name.TextChanged+=(s,e)=>UpdatePreviewText();
            UpdateAppearance();
        }
        static Button IconButton() {
            Button b=new Button { Dock=DockStyle.Fill,Margin=new Padding(3),FlatStyle=FlatStyle.Flat,BackColor=Theme.Surface2,
                UseVisualStyleBackColor=false,Cursor=Cursors.Hand };
            b.FlatAppearance.BorderSize=1; b.FlatAppearance.BorderColor=Theme.Border; b.FlatAppearance.MouseOverBackColor=Theme.Selected;
            return b;
        }
        void UpdateAppearance() {
            Image old=preview.Image; preview.Image=IconArt.Render(selectedIcon,selectedColor,58); if(old!=null) old.Dispose();
            for(int i=0;i<iconButtons.Count;i++) {
                Button b=iconButtons[i]; Image prev=b.Image; b.Image=IconArt.Render(IconArt.Keys[i],selectedColor,31); if(prev!=null) prev.Dispose();
                b.BackColor=IconArt.Keys[i]==selectedIcon?Theme.Selected:Theme.Surface2;
                b.FlatAppearance.BorderColor=IconArt.Keys[i]==selectedIcon?Theme.Accent:Theme.Border;
                b.FlatAppearance.BorderSize=IconArt.Keys[i]==selectedIcon?2:1;
            }
            for(int i=0;i<colorButtons.Count;i++) {
                bool selected=IconArt.Hex(selectedColor)==IconArt.Palette[i];
                colorButtons[i].FlatAppearance.BorderColor=selected?Color.White:Theme.Border;
                colorButtons[i].FlatAppearance.BorderSize=selected?2:1;
            }
            UpdatePreviewText();
        }
        void UpdatePreviewText() {
            previewText.Text=(String.IsNullOrWhiteSpace(name.Text)?"Aperçu du profil":name.Text)+"\n"+IconArt.Hex(selectedColor)+(customColor?" • personnalisée":" • par défaut");
        }
        static void Field(TableLayoutPanel grid,int row,string title,Control control) {
            grid.Controls.Add(Theme.Label(title,true),0,row);
            grid.Controls.Add(control,0,row+1);
        }
        static void Populate(ComboBox combo,AudioState state,int flow,Selector previous) {
            if(previous!=null) {
                Device resolved=state.Resolve(previous,flow);
                combo.Items.Add(new DeviceChoice { Selector=previous.Copy(),Text=resolved==null?"[Indisponible] "+previous.ToString():"[Actuel] "+resolved.Name });
            }
            foreach(Device d in state.Devices.Where(d=>d.Flow==flow)) {
                string text=d.Name;
                if(state.Devices.Count(x=>x.Flow==flow&&String.Equals(x.Name,d.Name,StringComparison.OrdinalIgnoreCase))>1) text+=" — "+d.Id;
                combo.Items.Add(new DeviceChoice { Selector=Selector.From(d),Text=text });
            }
            combo.SelectedIndex=previous==null?-1:0;
        }
        void ValidateProfile() {
            string label=name.Text.Trim();
            string shortcut=hotkey.Text.Trim();
            if(shortcut!="") {
                shortcut=ShortcutSpec.Normalize(shortcut);
                if(shortcut==null) { Error("Raccourci invalide. Utilise Capturer ou saisis par exemple Ctrl+Alt+H."); return; }
            }
            if(String.IsNullOrWhiteSpace(label)||output.SelectedItem==null||input.SelectedItem==null) { Error("Renseignez le nom, la sortie et le microphone."); return; }
            if(others.Any(p=>String.Equals(p.Name,label,StringComparison.CurrentCultureIgnoreCase))) { Error("Ce nom de profil existe déjà."); return; }
            if(shortcut!=""&&others.Any(p=>String.Equals(ShortcutSpec.Normalize(p.Hotkey),shortcut,StringComparison.Ordinal))) { Error("Ce raccourci est déjà associé à un profil."); return; }
            Result=new Profile { Name=label,Output=((DeviceChoice)output.SelectedItem).Selector,Input=((DeviceChoice)input.SelectedItem).Selector,
                Icon=selectedIcon,IconColor=customColor?IconArt.Hex(selectedColor):null,Hotkey=shortcut };
            DialogResult=DialogResult.OK; Close();
        }
        void Error(string text) { MessageBox.Show(this,text,"Profil audio",MessageBoxButtons.OK,MessageBoxIcon.Warning); }
        protected override void Dispose(bool disposing) {
            if(disposing) {
                tips.Dispose(); if(preview!=null&&preview.Image!=null) { preview.Image.Dispose(); preview.Image=null; }
                foreach(Button b in iconButtons) if(b.Image!=null) { b.Image.Dispose(); b.Image=null; }
            }
            base.Dispose(disposing);
        }
    }

    internal sealed class AboutForm : Form {
        public AboutForm(Action openLog) {
            Text="À propos de SwitchSound"; Font=new Font("Segoe UI",10); BackColor=Theme.Bg; ForeColor=Theme.Text;
            Icon=Assets.Get("default"); StartPosition=FormStartPosition.CenterScreen; FormBorderStyle=FormBorderStyle.FixedDialog;
            MaximizeBox=false; MinimizeBox=false; ClientSize=new Size(440,300);
            TableLayoutPanel root=new TableLayoutPanel { Dock=DockStyle.Fill,Padding=new Padding(20),ColumnCount=1,RowCount=5 };
            foreach(int h in new[]{73,38,28,74,43}) root.RowStyles.Add(new RowStyle(SizeType.Absolute,h));
            Controls.Add(root);
            PictureBox logo=new PictureBox { Image=IconArt.ForProfile(null,66),SizeMode=PictureBoxSizeMode.CenterImage,Dock=DockStyle.Fill };
            logo.Disposed+=(s,e)=>{ if(logo.Image!=null) logo.Image.Dispose(); };
            root.Controls.Add(logo,0,0);
            Label title=Theme.Label("Angelus SwitchSound",false); title.TextAlign=ContentAlignment.MiddleCenter; title.Font=new Font("Segoe UI Semibold",20);
            root.Controls.Add(title,0,1);
            Label version=Theme.Label("Version "+Assembly.GetExecutingAssembly().GetName().Version.ToString(3),true); version.TextAlign=ContentAlignment.MiddleCenter;
            root.Controls.Add(version,0,2);
            Label description=Theme.Label("Gestion des profils audio Windows.\nSortie et microphone en un seul clic.\nApplication locale • C# / Core Audio",false);
            description.TextAlign=ContentAlignment.MiddleCenter; description.AutoEllipsis=false; root.Controls.Add(description,0,3);
            FlowLayoutPanel buttons=new FlowLayoutPanel { Dock=DockStyle.Fill,WrapContents=false,FlowDirection=FlowDirection.RightToLeft };
            Button close=Theme.Button("Fermer",true); close.DialogResult=DialogResult.OK; buttons.Controls.Add(close);
            Button log=Theme.Button("Journal",false); log.Click+=(s,e)=>openLog(); buttons.Controls.Add(log);
            root.Controls.Add(buttons,0,4); AcceptButton=close; CancelButton=close;
        }
    }
}
