using System;

namespace StreamerLifeTrue
{
    public sealed class SoundWorkshopRun : TimedFormatActivity
    {
        public const int WorkshopSeconds=72;
        private const int TaskSeconds=18;
        public SoundWorkshopRun(int seed):base(WorkshopSeconds,Build(seed)){}
        private static FormatTask[] Build(int seed)
        {
            var rng=new FormatRandom(seed);
            var kinds=new[]{0,1,2,3};rng.Shuffle(kinds);
            var tasks=new FormatTask[4];
            for(int step=0;step<tasks.Length;step++)
                tasks[step]=WorkshopDeck.Task(kinds[step],rng.Next(2),rng.Next(2)==1,step+1,step*TaskSeconds,(step+1)*TaskSeconds);
            return tasks;
        }
    }

    internal static class WorkshopDeck
    {
        internal static FormatTask Task(int kind,int scenario,bool swapped,int id,double begin,double end)
        {
            string key,title,prompt,evidence,first,second,good,bad;
            switch(kind)
            {
                case 0:
                    key="noise";title="Шум и паузы";
                    if(scenario==0){prompt="Убери слышимый фон в паузах, сохрани основной голосоподобный сигнал и тихую финальную ноту.";evidence="Смотри на фон до начала: чем ниже шум при целой финальной ноте, тем лучше.";first="Ровное вступление; финальная нота слышна.";second="Непрерывный шорох между нотами; финальная нота есть.";good="Фон заметно ниже, основная фраза и финальная нота сохранены.";bad="Фон остался слышен в паузах; тихая деталь не требует такого шума.";}
                    else{prompt="Снизь фон, но не убирай отдельный тихий сигнал в конце. Он важен зрителю.";evidence="Сравни отметку хвоста после 2,45 с. Простое выключение всего звука не подходит.";first="Тихий конец сохранён.";second="Тихий конец вырезан полностью.";good="Тихая конечная нота осталась; фоновый шум уже приглушён.";bad="Агрессивное отсечение стерло полезную тихую ноту.";}break;
                case 1:
                    key="gain";title="Усиление сигнала";
                    if(scenario==0){prompt="Голосоподобный фрагмент должен быть слышен без перегруза входного тракта.";evidence="Перегруз измерен до безопасного ослабления прослушки; громкость на выходе не исправляет срезанные вершины.";first="Естественные вершины сигнала.";second="Жёсткое потрескивание на сильных нотах.";good="Вход без срезанных вершинок; нормальный уровень сохранён.";bad="Перегруженный вход уже исказил сигнал. Уменьшение громкости вывода его не восстановит.";}
                    else{prompt="Верни нормальный слышимый уровень слишком тихому фрагменту без перегруза.";evidence="Сравни уровни RMS и пики; не ориентируйся только на полное отсутствие срезов.";first="Чёткий слышимый сигнал.";second="Очень слабый сигнал с сохранённой формой.";good="Фрагмент достаточно слышен и не перегружен.";bad="Срезов нет, но уровень слишком мал: зрителю трудно разобрать сигнал.";}break;
                case 2:
                    key="timing";title="Точное время перебивки";
                    if(scenario==0){prompt="Вставь короткую музыкальную перебивку после основной фразы, не закрывая её последнюю часть.";evidence="Финал тестовой фразы в 2,30 с. Перебивка не должна перекрывать этот фрагмент.";first="Перебивка после завершения фразы.";second="Ноты перебивки накладываются на последнюю часть фразы.";good="Основная фраза прозвучала полностью; переход отделён.";bad="Перебивка закрыла часть сообщения, хотя звучит не громче.";}
                    else{prompt="Подай подтверждающую перебивку почти сразу после короткого сигнала (задержка до 0,10 с).";evidence="Сигнал в 0,35 с: ищи вариант с правильной, а не просто длинной паузой.";first="Короткая реакция вслед за сигналом.";second="Большая задержка перед музыкальным ответом.";good="Подтверждение началось через 50 мс, вовремя.";bad="Подтверждение запоздало на 770 мс; обратная связь кажется оторванной.";}break;
                case 3:
                    key="clarity";title="Разборчивость звука";
                    if(scenario==0){prompt="Убери глухое звучание, сохрани среднюю область, где различаются тестовые слоги.";evidence="Полезная контрольная полоса 650–3200 Гц. Сравни долю энергии в ней.";first="Более отчётливые середины и чёткие переходы.";second="Глухой, слишком низкочастотный звук.";good="Средняя полоса сохранилась, различимые детали не вырезаны.";bad="Избыточное сглаживание убрало почти всю контрольную середину.";}
                    else{prompt="Убери навязчивый высокочастотный свист, не потеряв полезный контрольный тембр.";evidence="Сравни долю энергии выше 4 кГц; свист не несёт информации для задачи.";first="Контрольный тембр без сильного свиста.";second="Резкие высокие тоны поверх полезного сигнала.";good="Свист существенно слабее, исходный тембр сохранён.";bad="Слишком яркие частоты маскируют контрольный фрагмент.";}break;
                default:throw new ArgumentOutOfRangeException(nameof(kind));
            }
            var better=new FormatOption("Вариант "+(swapped?"B":"A"),first,key+scenario+"_0",true,good);
            var fault=new FormatOption("Вариант "+(swapped?"A":"B"),second,key+scenario+"_1",false,bad);
            return swapped?new FormatTask(id,title,prompt,evidence,true,begin,end,fault,better):new FormatTask(id,title,prompt,evidence,true,begin,end,better,fault);
        }
    }
}
