using UnityEngine; // базовая библиотека Unity

namespace SimulationCourse // то же пространство имён, что и у Gate
{
    // Менеджер трассы из рамок: следит за порядком пролёта, чистотой (без касаний), временем и подсветкой рамок
    public sealed class GateCourse : MonoBehaviour
    {
        // заготовленные цвета для перекладин рамок (static readonly — общие константы для всех)
        private static readonly Color PendingColor = new Color(0.9f, 0.9f, 0.9f); // светло-серый: рамка ещё ждёт своей очереди
        private static readonly Color NextColor = new Color(1f, 0.8f, 0.1f); // жёлтый: следующая целевая рамка
        private static readonly Color PassedCleanColor = new Color(0.2f, 0.8f, 0.3f); // зелёный: пройдена чисто (без касаний)
        private static readonly Color PassedTouchedColor = new Color(1f, 0.35f, 0.1f); // оранжевый: рамка задета дроном

        [SerializeField] private Rigidbody _vehicle; // ссылка на Rigidbody нашего дрона (чтобы не реагировать на чужие объекты)
        [SerializeField] private Gate[] _gates; // массив всех 5 рамок в строго правильном порядке пролёта

        private bool _running; // идёт ли сейчас отсчёт секундомера (включается после первой рамки)

        public int Passed { get; private set; } // сколько всего рамок пролетела (и индекс следующей нужной рамки)
        public int CleanPassed { get; private set; } // сколько рамок пройдено ЧИСТО (без касаний перекладин)
        public int TotalTouches { get; private set; } // сколько всего рамок было задето за попытку
        public int Total => _gates != null ? _gates.Length : 0; // общее число рамок на трассе (5)
        public bool Finished => _gates != null && Passed >= _gates.Length; // true, когда пройдены все рамки
        public float Elapsed { get; private set; } // прошедшее время заезда в секундах
        public string LastStatusMessage { get; private set; } = "Готов к старту"; // текстовая подсказка последнего события для HUD

        public Rigidbody Vehicle // свойство для доступа к дрону из других скриптов
        {
            get => _vehicle; // получить Rigidbody дрона
            set => _vehicle = value; // назначить Rigidbody дрона
        }

        public Gate[] Gates // свойство для доступа к массиву рамок
        {
            get => _gates; // получить массив рамок
            set => _gates = value; // назначить массив рамок
        }

        private void Awake() // выполняется при запуске сцены
        {
            BindGates(); // привязываю все рамки к этой трассе и раздаю им номера 0..4
            RefreshColors(); // крашу 1-ю рамку в жёлтый, остальные в серый
        }

        private void BindGates() // раздаёт каждой рамке ссылку на GateCourse и её порядковый номер
        {
            if (_gates != null) // проверка, что массив задан
            {
                for (int i = 0; i < _gates.Length; i++) // цикл по всем рамкам от 0 до конца
                {
                    if (_gates[i] != null) // если рамка не пустая
                    {
                        _gates[i].Bind(this, i); // вызываю Bind на рамке, передаю себя и номер i
                    }
                }
            }
        }

        private void Update() // каждый кадр тикает таймер
        {
            if (_running && !Finished) Elapsed += Time.deltaTime; // пока заезд идёт и не финишировал — прибавляю время кадра
        }

        // вызывается из Gate, когда дрон стукнулся о перекладину
        public void OnGateTouched(Gate gate)
        {
            TotalTouches++; // увеличиваю счётчик штрафных касаний
            LastStatusMessage = $"⚠️ Касание перекладины рамки #{gate.Index + 1}! Пролёт НЕ является чистым."; // обновляю сообщение для экрана
            Debug.LogWarning($"[Трасса] {LastStatusMessage}"); // дублирую предупреждение в консоль
            RefreshColors(); // перекрашиваю задетую рамку в оранжевый
        }

        // вызывается из Gate, когда дрон влетает в центральный триггер ворот
        public void OnGateEntered(Gate gate, Rigidbody body)
        {
            // проверяю 3 условия: влетел именно наш дрон, трасса ещё не закончена, и это именно следующая по очереди рамка
            if (body != _vehicle || Finished || gate.Index != Passed) return;

            // беру вектор скорости дрона (для Unity 6 linearVelocity, для старых velocity)
#if UNITY_6000_0_OR_NEWER
            Vector3 vel = body.linearVelocity; // скорость дрона в Unity 6
#else
            Vector3 vel = body.velocity; // скорость дрона в старых версиях
#endif
            // проверяю направление полёта через скалярное произведение: если <= 0, значит летим задом наперёд — не засчитываю
            if (Vector3.Dot(vel, gate.transform.forward) <= 0f) return;

            _running = true; // запускаю таймер (сработает с первой рамки и продолжит идти)

            if (!gate.WasTouched) // если перекладины этой рамки не были задеты
            {
                CleanPassed++; // засчитываю чистый пролёт
                LastStatusMessage = $"✅ Рамка #{gate.Index + 1} пройдена ЧИСТО!"; // сообщение об успехе для HUD
                Debug.Log($"[Трасса] {LastStatusMessage}"); // лог в консоль
            }
            else // если до этого успели удариться о перекладину этой рамки
            {
                LastStatusMessage = $"⚠️ Рамка #{gate.Index + 1} задета: пролёт НЕ чистый!"; // сообщение о нечистом пролёте
                Debug.LogWarning($"[Трасса] {LastStatusMessage}"); // предупреждение в консоль
            }

            Passed++; // увеличиваю счётчик пройденных рамок (следующая цель сдвигается на +1)
            RefreshColors(); // обновляю подсветку всех рамок
        }

        public void RefreshColors() // перекрашивает все рамки согласно текущему прогрессу
        {
            if (_gates == null) return; // если массив пустой — выхожу
            for (int i = 0; i < _gates.Length; i++) // цикл по каждой рамке
            {
                if (_gates[i] != null) // проверка на null
                {
                    Color c; // сюда запишу выбранный цвет
                    if (i < Passed) // если рамка уже пройдена
                    {
                        // задетая — оранжевая, чистая — зелёная
                        c = _gates[i].WasTouched ? PassedTouchedColor : PassedCleanColor;
                    }
                    else if (i == Passed) // если это текущая следующая цель
                    {
                        // если уже стукнулись о неё на подлёте — оранжевая, иначе жёлтая
                        c = _gates[i].WasTouched ? PassedTouchedColor : NextColor;
                    }
                    else // будущие рамки дальше по коридору
                    {
                        c = PendingColor; // светло-серый цвет ожидания
                    }
                    _gates[i].SetColor(c); // применяю цвет к 4 перекладинам рамки
                }
            }
        }

        public void ResetCourse() // полный сброс трассы (вызывается по клавише R из DroneHUD)
        {
            _running = false; // останавливаю таймер
            Passed = 0; // обнуляю пройденные рамки
            CleanPassed = 0; // обнуляю чистые пролёты
            TotalTouches = 0; // обнуляю касания
            Elapsed = 0f; // обнуляю время
            LastStatusMessage = "Трасса сброшена. Готов к старту!"; // сбрасываю статусную строку

            if (_gates != null) // сбрасываю флаг касания на каждой рамке
            {
                foreach (Gate g in _gates) // цикл по всем рамкам
                {
                    if (g != null) g.ResetGate(); // ставлю WasTouched = false
                }
            }
            RefreshColors(); // возвращаю исходную подсветку (1-я жёлтая, остальные серые)
        }
    }
}
