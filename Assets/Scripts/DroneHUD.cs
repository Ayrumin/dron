using UnityEngine; // базовая библиотека Unity
using SimulationCourse; // подключаю пространство имён, чтобы видеть класс GateCourse
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem; // новая система ввода для кнопки R (рестарт)
#endif

// Скрипт экранного интерфейса (HUD): рисует панель со счётчиком рамок, таймером, параметрами полёта и подсказкой клавиш
public class DroneHUD : MonoBehaviour
{
    [SerializeField] private GateCourse gateCourse; // ссылка на трассу, откуда беру счётчик рамок и таймер
    [SerializeField] private DroneAutoLevel droneAutoLevel; // ссылка на стабилизатор, откуда беру угол наклона и статус ВКЛ/ВЫКЛ
    [SerializeField] private Rigidbody droneRigidbody; // ссылка на физику дрона, чтобы читать скорость и сбрасывать её при рестарте

    private Vector3 initialDronePosition; // запоминаю стартовую позицию дрона для перезапуска на R
    private Quaternion initialDroneRotation; // запоминаю стартовый поворот дрона для перезапуска на R

    private GUIStyle headerStyle; // стиль шрифта для главного заголовка (крупный жёлтый жирный)
    private GUIStyle highlightStyle; // стиль шрифта для подзаголовков разделов (зелёный жирный)
    private GUIStyle warningStyle; // стиль шрифта для предупреждений о касаниях (оранжевый жирный)
    private GUIStyle labelStyle; // стиль для обычного белого текста
    private GUIStyle boxStyle; // стиль для тёмного полупрозрачного фона плашки
    private bool stylesInitialized = false; // флаг, чтобы создавать стили один раз, а не каждый кадр

    private void Start() // срабатывает один раз в начале игры
    {
        if (gateCourse == null) gateCourse = Object.FindFirstObjectByType<GateCourse>(); // если трасса не указана, нахожу на сцене
        if (droneAutoLevel == null) droneAutoLevel = GetComponent<DroneAutoLevel>(); // нахожу стабилизатор на этом же дроне
        if (droneRigidbody == null) droneRigidbody = GetComponent<Rigidbody>(); // нахожу Rigidbody на этом же дроне

        initialDronePosition = transform.position; // сохраняю точку старта дрона
        initialDroneRotation = transform.rotation; // сохраняю начальную ориентацию дрона
    }

    private void Update() // каждый кадр проверяю, нажата ли клавиша R для перезапуска
    {
        bool resetPressed = false; // флаг нажатия рестарта в текущем кадре
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame) // проверка R в новой системе ввода
        {
            resetPressed = true; // отметила, что нажали R
        }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        if (!resetPressed && Input.GetKeyDown(KeyCode.R)) // запасная проверка R в старой системе ввода
        {
            resetPressed = true; // отметила, что нажали R
        }
#endif
        if (resetPressed) // если R нажата
        {
            ResetDrone(); // возвращаю дрон на старт и обнуляю трассу
        }
    }

    public void ResetDrone() // мгновенный перезапуск попытки
    {
        if (droneRigidbody != null) // если физика есть
        {
#if UNITY_6000_0_OR_NEWER
            droneRigidbody.linearVelocity = Vector3.zero; // обнуляю линейную скорость дрона (Unity 6)
            droneRigidbody.angularVelocity = Vector3.zero; // обнуляю скорость вращения дрона
#else
            droneRigidbody.velocity = Vector3.zero; // обнуляю линейную скорость (старые Unity)
            droneRigidbody.angularVelocity = Vector3.zero; // обнуляю угловую скорость
#endif
            droneRigidbody.position = initialDronePosition; // телепортирую физическое тело на старт
            droneRigidbody.rotation = initialDroneRotation; // выравниваю физический поворот на стартовый
        }
        transform.position = initialDronePosition; // дублирую позицию в Transform
        transform.rotation = initialDroneRotation; // дублирую поворот в Transform

        if (gateCourse != null) // если трасса найдена
        {
            gateCourse.ResetCourse(); // сбрасываю счётчики, таймер и цвета всех рамок
        }
    }

    private void InitStyles() // одноразовая настройка шрифтов и фона для OnGUI
    {
        if (stylesInitialized) return; // если уже настроены — сразу выхожу

        headerStyle = new GUIStyle(GUI.skin.label) // стиль главного заголовка на базе стандартного текста
        {
            fontSize = 15, // размер шрифта 15
            fontStyle = FontStyle.Bold, // жирный шрифт
            normal = { textColor = new Color(1f, 0.85f, 0.2f) } // золотисто-жёлтый цвет
        };

        highlightStyle = new GUIStyle(GUI.skin.label) // стиль заголовков блоков
        {
            fontSize = 13, // размер шрифта 13
            fontStyle = FontStyle.Bold, // жирный
            normal = { textColor = new Color(0.2f, 1f, 0.5f) } // ярко-зелёный цвет
        };

        warningStyle = new GUIStyle(GUI.skin.label) // стиль для сообщений об ударах о рамки
        {
            fontSize = 12, // размер 12
            fontStyle = FontStyle.Bold, // жирный
            normal = { textColor = new Color(1f, 0.4f, 0.2f) } // оранжево-красный цвет
        };

        labelStyle = new GUIStyle(GUI.skin.label) // стиль обычных строк телеметрии
        {
            fontSize = 12, // размер 12
            normal = { textColor = Color.white } // белый цвет
        };

        boxStyle = new GUIStyle(GUI.skin.box); // стиль фоновой прямоугольной подложки
        Texture2D bgTex = new Texture2D(1, 1); // создаю однопиксельную текстуру для сплошного цвета фона
        bgTex.SetPixel(0, 0, new Color(0.06f, 0.08f, 0.12f, 0.88f)); // тёмно-синий цвет с прозрачностью 88%
        bgTex.Apply(); // применяю заливку пикселя к текстуре
        boxStyle.normal.background = bgTex; // назначаю эту текстуру фоном окна

        stylesInitialized = true; // помечаю, что стили готовы
    }

    private void OnGUI() // встроенный метод Unity для отрисовки простого 2D-интерфейса поверх экрана
    {
        InitStyles(); // убеждаюсь, что стили шрифтов созданы

        float width = 380f; // ширина плашки в пикселях
        float height = 370f; // высота плашки в пикселях
        Rect rect = new Rect(16f, 16f, width, height); // прямоугольник в левом верхнем углу с отступом 16 px

        GUI.Box(rect, GUIContent.none, boxStyle); // рисую тёмный полупрозрачный прямоугольник фона
        // открываю область авто-разметки текста с внутренними отступами от краёв рамки
        GUILayout.BeginArea(new Rect(rect.x + 14f, rect.y + 10f, rect.width - 28f, rect.height - 20f));

        GUILayout.Label("Задание №2: Дрон сквозь рамки", headerStyle); // заголовок плашки
        GUILayout.Space(4f); // небольшой вертикальный отступ 4 px

        // Блок статистики прохождения рамок
        GUILayout.Label("ТРАССА И ЧИСТОТА ПРОЛЁТА:", highlightStyle); // подзаголовок блока
        int passed = gateCourse != null ? gateCourse.Passed : 0; // сколько рамок пройдено (или 0, если трассы нет)
        int clean = gateCourse != null ? gateCourse.CleanPassed : 0; // сколько чистых пролётов
        int touches = gateCourse != null ? gateCourse.TotalTouches : 0; // сколько касаний перекладин
        int total = gateCourse != null ? gateCourse.Total : 5; // всего рамок на трассе
        float elapsed = gateCourse != null ? gateCourse.Elapsed : 0f; // время таймера в секундах
        bool finished = gateCourse != null && gateCourse.Finished; // закончена ли трасса

        GUILayout.Label($"  • Пройдено рамок: {passed} из {total}", labelStyle); // вывожу общий счётчик рамок
        // вывожу число чистых пролётов: зелёным, если все пролёты чистые, иначе оранжевым
        GUILayout.Label($"  • ЧИСТЫХ пролётов (без касаний): <color={(clean == passed ? "#33FF55" : "#FFAA33")}>{clean} из {total}</color>", labelStyle);
        // вывожу число касаний: зелёным если 0, красным если задевали
        GUILayout.Label($"  • Касаний перекладин: <color={(touches == 0 ? "#33FF55" : "#FF4444")}>{touches}</color>", labelStyle);

        int mins = Mathf.FloorToInt(elapsed / 60f); // считаю целые минуты из секунд
        float secs = elapsed % 60f; // остаток секунд с сотыми долями
        GUILayout.Label($"  • Время: {mins:00}:{secs:00.00}", labelStyle); // вывожу таймер в формате ММ:СС.СС

        if (gateCourse != null && !string.IsNullOrEmpty(gateCourse.LastStatusMessage)) // если есть текст статуса
        {
            // рисую статусное сообщение (оранжевым, если были касания)
            GUILayout.Label($"  • {gateCourse.LastStatusMessage}", touches > 0 ? warningStyle : labelStyle);
        }

        if (finished) // когда все 5 рамок пройдены — показываю итоговый баннер
        {
            if (clean == total) // если не было ни одного касания
            {
                GUILayout.Label("  🏆 ИДЕАЛЬНО: ВСЕ 5 РАМОК ПРОЙДЕНЫ ЧИСТО!", highlightStyle); // поздравление с идеальным пролётом
            }
            else // если какие-то рамки задели
            {
                GUILayout.Label($"  ⚠️ ФИНИШ: {clean} из {total} чистых. Задеваний: {touches}", warningStyle); // итог с числом касаний
            }
        }

        GUILayout.Space(4f); // вертикальный отступ перед телеметрией
        GUILayout.Label("ДАННЫЕ ПОЛЁТА:", highlightStyle); // заголовок телеметрии
        float heightY = transform.position.y; // текущая высота дрона по оси Y в метрах
#if UNITY_6000_0_OR_NEWER
        float speed = droneRigidbody != null ? droneRigidbody.linearVelocity.magnitude : 0f; // модуль скорости дрона (Unity 6)
#else
        float speed = droneRigidbody != null ? droneRigidbody.velocity.magnitude : 0f; // модуль скорости (старые Unity)
#endif
        float tilt = droneAutoLevel != null ? droneAutoLevel.CurrentTiltAngle : 0f; // текущий угол наклона в градусах
        bool stab = droneAutoLevel != null && droneAutoLevel.IsStabilizationEnabled; // включён ли сейчас стабилизатор

        GUILayout.Label($"  • Высота: {heightY:F2} м | Скорость: {speed:F1} м/с", labelStyle); // вывожу высоту (2 знака) и скорость (1 знак)
        // вывожу угол наклона и статус стабилизатора (зелёным ВКЛ или красным ВЫКЛ)
        GUILayout.Label($"  • Наклон: {tilt:F1}° | Стабилизатор: {(stab ? "<color=#33FF55>ВКЛ (AutoLevel)</color>" : "<color=#FF4444>ВЫКЛ (Acro)</color>")}", labelStyle);

        GUILayout.Space(4f); // отступ перед шпаргалкой управления
        GUILayout.Label("УПРАВЛЕНИЕ:", highlightStyle); // заголовок блока управления
        GUILayout.Label("[W/S] — Тангаж | [A/D] — Крен | [Q/E] — Поворот", labelStyle); // первая строчка подсказки клавиш
        GUILayout.Label("[Space/Shift] — Газ | [H] — Стабилизатор | [R] — Рестарт", labelStyle); // вторая строчка подсказки клавиш

        GUILayout.EndArea(); // закрываю область разметки HUD
    }
}
