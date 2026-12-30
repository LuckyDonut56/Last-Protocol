using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;

// The archive and its bookmark belong to the physical tablet for the current game.
public sealed class EngineeringManual
{
    readonly struct Entry
    {
        public readonly string title, caption, body, note;
        public readonly ServiceDiagram.Figure figure;
        public Entry(string title, ServiceDiagram.Figure figure, string caption, string body, string note)
        {
            this.title=title;
            this.figure=figure;
            this.caption=caption;
            this.body=body;
            this.note=note;
        }
    }

    static readonly Entry[] archive =
    {
        new("Мультиметр", ServiceDiagram.Figure.Meter, "01 Дисплей    02 Режим    03 Щупы",
            "В режиме V сравните напряжение на входе и выходе блока. Чёрный щуп подключите к минусу, красный к плюсу. На паре «Цепь» измерьте сопротивление в омах или выберите прозвонку. Звук означает контакт, OL означает обрыв.",
            "Минус перед числом? Сначала проверь, какой щуп поставил на общий контакт."),
        new("Тепловизор", ServiceDiagram.Figure.Thermal, "01 Объектив    02 Прицел    03 Шкала",
            "В центре экрана измеряется температура поверхности. Сверяйтесь со шкалой справа. Для сравнения двух насосов наведитесь на корпус каждого привода при одинаковой нагрузке. ЛКМ фиксирует кадр вместе с показанием.",
            "Блестящий металл отражает тепло. Для сравнения я смотрю на матовые метки."),
        new("Электропитание", ServiceDiagram.Figure.Power, "01 Ввод    02 Блоки питания    03 Выход",
            "Щиты PDB распределяют питание между потребителями. Если на входе блока есть напряжение, а на выходе его нет, проверьте защиту и сам блок. Перед извлечением отключите секцию и убедитесь, что питание снято.",
            "Проверяй вход и выход по отдельности. Иначе легко списать исправный блок."),
        new("Серверная", ServiceDiagram.Figure.Racks, "01 Охлаждение    02 Стойки    03 Щиты",
            "От входа слева находятся теплообменники HX, справа — щиты PDB. Стойки SRV стоят двумя рядами по три. На терминале у входа сравните состояние обоих рядов. Выдвижные модули осматривают на верстаке.",
            "Ввод 23–25 В (номинал 24 В). PDB-01 и PDB-02 включены. Выходные линии — 6 из 6."),
        new("Насос охлаждения", ServiceDiagram.Figure.Pump, "01 Привод    02 Муфта    03 Крыльчатка",
            "Муфта передаёт вращение от двигателя к крыльчатке. Перегрев при слабом потоке может означать заклинивание. Перед осмотром отключите привод, закройте оба вентиля и сбросьте давление латунным клапаном.",
            "Ослабь обе опоры. Совмести белые риски на муфте и проверь, свободно ли вращается вал."),
        new("Реактор", ServiceDiagram.Figure.Reactor, "01 Питание    02 Контуры    03 Пуск",
            "Защита запрещает пуск при разрыве цепи или неверном давлении. Проверьте сообщение на панели и предохранители. Рабочий диапазон каждого из четырёх контуров — от 50 до 60 кПа.",
            "Контуры связаны по кругу. После четвёртого снова проверь первый."),
        new("Оранжерея", ServiceDiagram.Figure.Leaves, "01 Подача    02 Лотки    03 Возврат",
            "Вода проходит через лотки и возвращается в магистраль. Если сохнет один ряд, осмотрите его ответвление. Если вянут все растения, проверьте общую подачу, освещение и движение воздуха.",
            "Сравни соседние лотки. Так проще понять, где пропала вода."),
        new("Криоотсек", ServiceDiagram.Figure.Cryo, "01 Капсула    02 Датчик    03 Монитор",
            "Локальный контроллер следит за состоянием пассажира и поддерживает режим криосна. Сигнал на экране относится к конкретной капсуле. При потере связи с сетью проверьте местную индикацию.",
            "Карточку пассажира всегда сверяю с номером капсулы."),
        new("Генетический архив", ServiceDiagram.Figure.Vault, "01 Баки    02 Контур    03 Терминал",
            "В хранилище шестнадцать баков. На терминале в тамбуре выберите нужный номер и сверьте его с маркировкой за стеклом. Сравните состояние соседних баков, чтобы отличить местный сбой от общего.",
            "Перед входом в чистую зону проверь защитную одежду в тамбуре."),
        new("Шлюзовая", ServiceDiagram.Figure.Hatch, "01 Скафандр    02 Шлюз    03 Люк",
            "Шлюз отделяет жилую палубу от вакуума. Перед выходом проверяют запас воздуха, герметичность скафандра и связь. Блокировка наружного люка сохраняется, пока давление не выровнено.",
            "Инструмент закрепи до начала цикла. В невесомости искать его придётся долго."),
        new("Двигательная", ServiceDiagram.Figure.Engine, "01 Бак    02 Магистраль    03 Двигатели",
            "Из общего бака рабочее тело поступает к двум двигательным узлам. Сверьте показания на пульте и осмотрите линии с площадки. Локальная проверка оборудования не меняет курс корабля.",
            "Начинай осмотр с площадки. Оттуда видно, куда идёт каждая труба."),
        new("Спектрометр", ServiceDiagram.Figure.Spectrum, "01 Вход    02 Спектр    03 Эталон",
            "Прибор разделяет свет по длинам волн. Положение линий помогает определить состав атмосферы. Перед сравнением с архивом проверьте калибровку по эталону и условия наблюдения.",
            "К каждому замеру сохраняю исходный спектр. Одной сводки для сравнения мало.")
    };

    static readonly Color Ink = new Color32(16,34,31,255);
    static readonly Color Green = new Color32(18,107,89,255);
    static readonly Color Mint = new Color32(184,232,216,255);
    readonly Transform index, page;
    readonly TMP_Text heading, caption, body, note, number, pinLabel;
    readonly ServiceDiagram figure;
    readonly Button resume;
    int current, bookmark = -1;

    static TMP_Text Text(Transform parent,string value,float x,float y,float w,float h,float size,Color color,
        TextAlignmentOptions align=TextAlignmentOptions.Left)
    {
        var label=DeckUI.Label(parent,value,x,y,w,h,size,color,align);
        label.textWrappingMode=TextWrappingModes.Normal;
        label.fontStyle=FontStyles.Bold;
        label.enableAutoSizing=true;
        label.fontSizeMin=size*.84f;
        label.fontSizeMax=size;
        return label;
    }

    static Button ButtonAt(Transform parent,string title,float x,float y,float w,Color tint,UnityAction action)
    {
        var panel=DeckUI.Panel(parent,title,x,y,w,68,tint);
        TabletInteraction.Bind(panel.GetComponent<Image>(),action,tint);
        Text(panel,title,0,0,w-20,60,26,Ink,TextAlignmentOptions.Center);
        return panel.GetComponent<Button>();
    }

    public EngineeringManual(Transform root)
    {
        index=DeckUI.Box(root,"Contents",0,0,840,1080);
        page=DeckUI.Box(root,"Article",0,0,840,1080);
        var title=Text(index,"Справочник",0,290,736,94,57,Ink);
        title.font=UITheme.Main.Heading;
        Text(index,"ИНЖЕНЕРНАЯ СЛУЖБА     /     КОВЧЕГ",0,209,736,50,23,Green);
        resume=ButtonAt(index,"К закладке",224,414,288,Mint,()=>Show(bookmark));
        for(int i=0;i<archive.Length;i++)
        {
            int id=i;
            float x=i%2==0?-188:188, y=108-107*(i/2);
            var row=DeckUI.Panel(index,archive[i].title,x,y,360,96,Color.white);
            TabletInteraction.Bind(row.GetComponent<Image>(),()=>Show(id),Color.white);
            Text(row,(i+1).ToString("00"),-144,0,48,58,22,Green);
            Text(row,archive[i].title,29,0,272,88,27,Ink);
        }

        ButtonAt(page,"Оглавление",203,414,330,Color.white,Contents);
        heading=Text(page,"",0,300,736,92,46,Ink);
        heading.font=UITheme.Main.Heading;
        var plate=DeckUI.Panel(page,"Drawing",0,132,736,222,new Color32(221,238,232,255));
        figure=DeckUI.Box(plate,"Figure",0,0,730,220).gameObject.AddComponent<ServiceDiagram>();
        figure.raycastTarget=false;
        caption=Text(page,"",0,-14,736,59,25,Green,TextAlignmentOptions.Center);
        caption.textWrappingMode=TextWrappingModes.NoWrap;
        body=Text(page,"",0,-174,736,235,30,Ink,TextAlignmentOptions.TopLeft);
        var aside=DeckUI.Panel(page,"Engineer note",0,-370,736,142,new Color32(251,237,208,255));
        Text(aside,"ЗАМЕТКА ИНЖЕНЕРА",0,41,690,40,20,Green);
        note=Text(aside,"",0,-16,690,84,25,Ink);
        note.fontStyle=FontStyles.Bold | FontStyles.Italic;
        ButtonAt(page,"Назад",-283,-489,170,Color.white,()=>Show((current+archive.Length-1)%archive.Length));
        ButtonAt(page,"Далее",283,-489,170,Color.white,()=>Show((current+1)%archive.Length));
        var pin=ButtonAt(page,"Закрепить",0,-489,350,Mint,Toggle);
        pinLabel=pin.GetComponentInChildren<TMP_Text>();
        number=Text(page,"",0,414,180,54,23,Green,TextAlignmentOptions.Center);
    }

    public void Open()
    {
        if(bookmark>=0) Show(bookmark);
        else Contents();
    }

    void Contents()
    {
        page.gameObject.SetActive(false);
        index.gameObject.SetActive(true);
        resume.gameObject.SetActive(bookmark>=0);
    }

    void Toggle()
    {
        bookmark=bookmark==current ? -1 : current;
        UpdatePin();
    }

    void UpdatePin() => pinLabel.text=bookmark==current ? "Снять закладку" : "Закрепить";

    void Show(int id)
    {
        current=id;
        index.gameObject.SetActive(false);
        page.gameObject.SetActive(true);
        var entry=archive[id];
        heading.text=entry.title;
        figure.SetFigure(entry.figure);
        caption.text=entry.caption;
        body.text=entry.body;
        note.text=entry.note;
        number.text=$"{id+1:00} / {archive.Length:00}";
        UpdatePin();
    }
}


