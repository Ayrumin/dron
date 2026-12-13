using UnityEngine; // базовая библиотека Unity

namespace SimulationCourse // пространство имён из задания для скриптов трассы и ворот
{
    // Скрипт одной рамки (ворот): отслеживает пролёт через триггер в центре и касания перекладин
    [RequireComponent(typeof(BoxCollider))] // на корневом объекте рамки обязательно должен быть BoxCollider (триггер проёма)
    public sealed class Gate : MonoBehaviour // sealed значит, что от этого класса нельзя наследоваться
    {
        [SerializeField] private Renderer[] _frame; // массив из 4 рендереров перекладин рамки (Left, Right, Top, Bottom), чтобы красить их

        private GateCourse _course; // ссылка на менеджер всей трассы, куда рамка сообщает о событиях

        public int Index { get; private set; } // порядковый номер этой рамки на трассе (0..4)
        public bool WasTouched { get; private set; } // флаг: задел ли дрон перекладину этой рамки (true = пролёт не чистый)

        public void Bind(GateCourse course, int index) // метод привязки рамки к трассе (вызывается из GateCourse при старте)
        {
            _course = course; // запоминаю ссылку на трассу
            Index = index; // запоминаю свой номер в очереди
            WasTouched = false; // на старте касаний не было
            GetComponent<BoxCollider>().isTrigger = true; // включаю режим триггера у проёма, чтобы дрон пролетал сквозь него, а не бился

            // пробегаю по всем 4 перекладинам и вешаю на каждую скрипт GateBar для отслеживания столкновений
            if (_frame != null) // проверяю, что массив перекладин не пустой
            {
                foreach (Renderer part in _frame) // цикл по каждой из 4 перекладин
                {
                    if (part != null) // проверка, что элемент не пустой
                    {
                        GateBar bar = part.GetComponent<GateBar>(); // ищу, есть ли уже GateBar на перекладине
                        if (bar == null) bar = part.gameObject.AddComponent<GateBar>(); // если нет — добавляю автоматически
                        bar.Init(this); // передаю перекладине ссылку на эту рамку Gate
                    }
                }
            }
        }

        public void SetColor(Color color) // красит все 4 перекладины рамки в нужный цвет (серый/жёлтый/зелёный/оранжевый)
        {
            if (_frame == null) return; // если перекладин нет — выхожу
            foreach (Renderer part in _frame) // перебираю все перекладины
            {
                if (part != null) // проверка на null
                {
                    part.material.color = color; // меняю цвет материала перекладины
                }
            }
        }

        // срабатывает, когда дрон физически стукнулся о любую перекладину этой рамки
        public void NotifyBarCollision()
        {
            if (!WasTouched) // засчитываю касание для этой рамки только один раз, чтобы не спамить
            {
                WasTouched = true; // помечаю, что рамка задета (чистого пролёта уже не будет)
                if (_course != null) // если трасса привязана
                {
                    _course.OnGateTouched(this); // сообщаю трассе о касании (обновит счётчик касаний и цвет)
                }
            }
        }

        public void ResetGate() // сброс состояния рамки при перезапуске трассы (клавиша R)
        {
            WasTouched = false; // снова считаю, что касаний не было
        }

        private void OnTriggerEnter(Collider other) // срабатывает, когда какой-то коллайдер влетает в центральный проём рамки
        {
            if (_course == null || other.attachedRigidbody == null) return; // если нет трассы или у вошедшего объекта нет Rigidbody — игнорирую
            _course.OnGateEntered(this, other.attachedRigidbody); // передаю в трассу саму рамку и Rigidbody того, кто влетел
        }
    }

    // Вспомогательный компонент на каждой из 4 твёрдых перекладин рамки
    public class GateBar : MonoBehaviour
    {
        private Gate _gate; // ссылка на родительскую рамку Gate

        public void Init(Gate gate) // сохраняю ссылку на рамку при инициализации
        {
            _gate = gate; // запоминаю родительский Gate
        }

        private void OnCollisionEnter(Collision collision) // срабатывает при реальном физическом ударе дрона о перекладину
        {
            if (_gate != null && collision.rigidbody != null) // проверяю, что стукнулся физический объект (наш дрон)
            {
                _gate.NotifyBarCollision(); // сообщаю рамке, что её перекладину задели
            }
        }
    }
}
