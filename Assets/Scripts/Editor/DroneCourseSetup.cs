#if UNITY_EDITOR // этот скрипт работает только внутри редактора Unity (не попадает в финальный билд)
using UnityEditor; // API редактора Unity (меню, SerializedObject и т.д.)
using UnityEditor.SceneManagement; // управление сохранением и статусом сцены в редакторе
using UnityEngine; // базовая библиотека Unity
using SimulationCourse; // доступ к классам Gate, GateBar и GateCourse

// Скрипт-помощник для автоматической сборки всей сцены (Tools -> Setup Drone Scene)
[InitializeOnLoad] // запускает статический конструктор автоматически при открытии проекта в Unity
public static class DroneCourseSetup
{
    static DroneCourseSetup() // статический конструктор редакторского класса
    {
        EditorApplication.delayCall += AutoSetupIfNeeded; // отложенный вызов проверки после полной загрузки редактора
    }

    private static void AutoSetupIfNeeded() // проверяет, нужно ли автоматически собрать сцену
    {
        if (Application.isPlaying) return; // во время нажатого Play ничего не пересобираю

        // если на сцене ещё нет объекта с DroneLift (то есть дрона ещё нет), собираю сцену сама
        if (Object.FindFirstObjectByType<DroneLift>() == null)
        {
            SetupScene(); // запускаю сборку
        }
    }

    [MenuItem("Tools/Setup Drone Scene", false, 1)] // добавляю кнопку в верхнее меню Unity: Tools -> Setup Drone Scene
    public static void SetupScene() // главный метод полной сборки сцены
    {
        // 1. Земля (пол полигона)
        GameObject ground = GameObject.Find("Ground"); // ищу существующий объект Ground
        if (ground == null) // если земли ещё нет — создаю её
        {
            ground = GameObject.CreatePrimitive(PrimitiveType.Plane); // стандартная плоскость 10х10 м
            ground.name = "Ground"; // задаю имя
            ground.transform.position = new Vector3(0f, 0f, 50f); // сдвигаю вперёд вдоль коридора рамок
            ground.transform.localScale = new Vector3(5f, 1f, 12f); // растягиваю до 50х120 метров

            Renderer r = ground.GetComponent<Renderer>(); // беру рендерер плоскости для покраски
            if (r != null) // если рендерер есть
            {
                Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"); // ищу шейдер URP или стандартный
                if (s != null) // если шейдер найден
                {
                    Material mat = new Material(s); // создаю материал
                    mat.color = new Color(0.2f, 0.23f, 0.26f); // задаю тёмно-серый цвет полигона
                    r.material = mat; // назначаю материал плоскости
                }
            }
        }

        // 2. Дрон (корневой объект на одном Rigidbody)
        GameObject drone = GameObject.Find("Drone"); // ищу старый дрон
        if (drone != null) // если уже был на сцене
        {
            Object.DestroyImmediate(drone); // удаляю, чтобы пересобрать чисто с нуля
        }

        drone = new GameObject("Drone"); // создаю пустой корневой объект дрона
        drone.transform.position = new Vector3(0f, 2.5f, 0f); // ставлю на стартовую высоту 2.5 м перед 1-й рамкой
        drone.transform.rotation = Quaternion.identity; // носом строго вдоль оси +Z без наклона

        // настраиваю единое физическое тело дрона
        Rigidbody rb = drone.AddComponent<Rigidbody>(); // добавляю Rigidbody
        rb.mass = 1.2f; // масса дрона 1.2 кг
#if UNITY_6000_0_OR_NEWER
        rb.linearDamping = 0.4f; // сопротивление воздуха линейному движению (Unity 6)
        rb.angularDamping = 2.0f; // сопротивление вращению для дополнительной плавности (Unity 6)
#else
        rb.drag = 0.4f; // линейное демпфирование (старые Unity)
        rb.angularDrag = 2.0f; // угловое демпфирование (старые Unity)
#endif
        rb.interpolation = RigidbodyInterpolation.Interpolate; // сглаживание движения между физическими тиками
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic; // точный поиск столкновений, чтобы не пролетать сквозь перекладины

        // один общий коллайдер дрона для ударов о рамки и срабатывания триггеров
        BoxCollider droneCol = drone.AddComponent<BoxCollider>(); // добавляю коробчатый коллайдер
        droneCol.size = new Vector3(0.8f, 0.2f, 0.8f); // размеры корпуса дрона 0.8 х 0.2 х 0.8 м

        // собираю визуальную модельку дрона (кубики и цилиндры без своих коллайдеров)
        BuildDroneVisuals(drone);

        // вешаю все 4 нужных скрипта управления и интерфейса на дрон
        DroneLift lift = drone.AddComponent<DroneLift>(); // подъёмная сила
        DroneAutoLevel autoLevel = drone.AddComponent<DroneAutoLevel>(); // стабилизатор горизонта
        DroneManualAttitude manual = drone.AddComponent<DroneManualAttitude>(); // ручное управление
        DroneHUD hud = drone.AddComponent<DroneHUD>(); // экранный интерфейс

        // 3. Камера от третьего лица
        Camera mainCam = Camera.main; // ищу главную камеру на сцене
        if (mainCam == null) // если вдруг её нет — создаю
        {
            GameObject camObj = new GameObject("Main Camera"); // создаю объект камеры
            mainCam = camObj.AddComponent<Camera>(); // добавляю компонент Camera
            camObj.tag = "MainCamera"; // ставлю тег главной камеры
        }
        mainCam.transform.position = new Vector3(0f, 3.8f, -4.5f); // начальная позиция камеры позади дрона
        mainCam.transform.rotation = Quaternion.Euler(15f, 0f, 0f); // слегка наклоняю взгляд вниз на 15°

        DroneCameraFollow follow = mainCam.GetComponent<DroneCameraFollow>(); // ищу скрипт следования
        if (follow == null) follow = mainCam.gameObject.AddComponent<DroneCameraFollow>(); // добавляю, если его нет
        follow.SetTarget(drone.transform); // привязываю камеру к дрону

        // 4. Коридор из 5 рамок разной высоты вдоль оси +Z с шагом 15 метров
        float[] gateHeights = new float[] { 2.8f, 4.2f, 2.3f, 3.8f, 3.0f }; // высоты центров всех 5 рамок
        Gate[] gateComponents = new Gate[gateHeights.Length]; // массив для сохранения созданных рамок

        // очищаю старые рамки Frame1..Frame10, если были на сцене
        for (int i = 1; i <= 10; i++)
        {
            GameObject oldFrame = GameObject.Find($"Frame{i}"); // ищу старую рамку по имени
            if (oldFrame != null) Object.DestroyImmediate(oldFrame); // удаляю её
        }

        // создаю 5 новых рамок на расстояниях 15, 30, 45, 60, 75 м
        for (int i = 0; i < gateHeights.Length; i++)
        {
            float zPos = (i + 1) * 15f; // координата Z с шагом 15 м
            float yPos = gateHeights[i]; // высота центра рамки из массива
            gateComponents[i] = CreateGateFrame($"Frame{i + 1}", new Vector3(0f, yPos, zPos)); // создаю рамку и сохраняю её компонент Gate
        }

        // 5. Объект менеджера трассы GateCourse
        GameObject courseObj = GameObject.Find("GateCourse"); // ищу старый GateCourse
        if (courseObj != null) Object.DestroyImmediate(courseObj); // удаляю старый

        courseObj = new GameObject("GateCourse"); // создаю новый объект GateCourse
        GateCourse course = courseObj.AddComponent<GateCourse>(); // вешаю компонент GateCourse

        // прописываю приватные поля _vehicle и _gates через SerializedObject, чтобы они сохранились в инспекторе сцены
        SerializedObject soCourse = new SerializedObject(course); // обёртка редактора для записи полей
        soCourse.FindProperty("_vehicle").objectReferenceValue = rb; // привязываю Rigidbody дрона
        SerializedProperty gatesProp = soCourse.FindProperty("_gates"); // нахожу массив _gates
        gatesProp.arraySize = gateComponents.Length; // задаю длину массива = 5
        for (int i = 0; i < gateComponents.Length; i++) // заполняю элементы массива рамками по порядку
        {
            gatesProp.GetArrayElementAtIndex(i).objectReferenceValue = gateComponents[i]; // записываю i-ю рамку
        }
        soCourse.ApplyModifiedProperties(); // применяю изменения к объекту

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene()); // помечаю сцену изменённой, чтобы можно было сохранить Ctrl+S
        Debug.Log("<color=green>[Дрон] Сцена 'Дрон сквозь рамки' успешно собрана и готова к запуску!</color>"); // пишу в консоль о готовности
    }

    // собирает одну рамку точно по размерам из таблицы в задании (проём 5х4 м, перекладина 0.25 м)
    private static Gate CreateGateFrame(string name, Vector3 position)
    {
        GameObject frame = new GameObject(name); // пустой корневой объект рамки
        frame.transform.position = position; // ставлю в нужную точку коридора
        frame.transform.rotation = Quaternion.identity; // ориентирую локальной осью +Z вперёд по трассе

        // создаю 4 перекладины-куба с точными координатами и размерами из задания
        Renderer leftR = CreateBar(frame.transform, "Left", new Vector3(-2.625f, 0f, 0f), new Vector3(0.25f, 4.5f, 0.25f)); // левая стойка
        Renderer rightR = CreateBar(frame.transform, "Right", new Vector3(2.625f, 0f, 0f), new Vector3(0.25f, 4.5f, 0.25f)); // правая стойка
        Renderer topR = CreateBar(frame.transform, "Top", new Vector3(0f, 2.125f, 0f), new Vector3(5f, 0.25f, 0.25f)); // верхняя перекладина
        Renderer bottomR = CreateBar(frame.transform, "Bottom", new Vector3(0f, -2.125f, 0f), new Vector3(5f, 0.25f, 0.25f)); // нижняя перекладина

        // добавляю центральный триггер проёма размером 5 х 4 х 0.5 м
        BoxCollider trigger = frame.AddComponent<BoxCollider>(); // добавляю BoxCollider на корень рамки
        trigger.size = new Vector3(5f, 4f, 0.5f); // размер ровно по внутреннему проёму
        trigger.isTrigger = true; // делаю триггером (непроходимой стены нет)

        // добавляю компонент Gate и записываю 4 рендерера перекладин в его массив _frame
        Gate gate = frame.AddComponent<Gate>(); // вешаю Gate
        SerializedObject so = new SerializedObject(gate); // обёртка для записи сериализуемых полей
        SerializedProperty frameArray = so.FindProperty("_frame"); // нахожу поле _frame
        frameArray.arraySize = 4; // 4 перекладины
        frameArray.GetArrayElementAtIndex(0).objectReferenceValue = leftR; // левая
        frameArray.GetArrayElementAtIndex(1).objectReferenceValue = rightR; // правая
        frameArray.GetArrayElementAtIndex(2).objectReferenceValue = topR; // верхняя
        frameArray.GetArrayElementAtIndex(3).objectReferenceValue = bottomR; // нижняя
        so.ApplyModifiedProperties(); // применяю запись

        // вешаю GateBar на каждую перекладину для фиксации касаний
        leftR.gameObject.AddComponent<GateBar>().Init(gate); // левая стойка
        rightR.gameObject.AddComponent<GateBar>().Init(gate); // правая стойка
        topR.gameObject.AddComponent<GateBar>().Init(gate); // верхняя перекладина
        bottomR.gameObject.AddComponent<GateBar>().Init(gate); // нижняя перекладина

        return gate; // возвращаю собранную рамку
    }

    // создаёт один куб-перекладину с физическим коллайдером (коллайдер НЕ удаляем, о него дрон может стукнуться)
    private static Renderer CreateBar(Transform parent, string name, Vector3 localPos, Vector3 scale)
    {
        GameObject bar = GameObject.CreatePrimitive(PrimitiveType.Cube); // создаю куб
        bar.name = name; // даю имя (Left/Right/Top/Bottom)
        bar.transform.SetParent(parent, false); // делаю дочерним объектом рамки
        bar.transform.localPosition = localPos; // локальная позиция относительно центра рамки
        bar.transform.localScale = scale; // масштаб перекладины

        Renderer r = bar.GetComponent<Renderer>(); // беру рендерер для назначения материала
        if (r != null) // если рендерер есть
        {
            Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"); // ищу шейдер
            if (s != null) // если найден
            {
                Material m = new Material(s); // создаю материал
                m.color = new Color(0.9f, 0.9f, 0.9f); // начальный светло-серый цвет
                r.material = m; // назначаю перекладине
            }
        }
        return r; // возвращаю Renderer перекладины
    }

    // строит внешний вид дрона (корпус, крестовина лучей и 4 винта — оранжевые спереди, синие сзади)
    private static void BuildDroneVisuals(GameObject drone)
    {
        Transform root = drone.transform; // родительский Transform дрона

        // центральный корпус
        GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cube); // куб корпуса
        body.name = "BodyVisual"; // имя
        body.transform.SetParent(root, false); // креплю к дрону
        body.transform.localScale = new Vector3(0.35f, 0.12f, 0.45f); // размеры корпуса
        Object.DestroyImmediate(body.GetComponent<Collider>()); // удаляю лишний коллайдер, чтобы был только один общий на корне
        SetColor(body, new Color(0.12f, 0.13f, 0.16f)); // тёмно-серый цвет

        // первый диагональный луч (повернут на +45°)
        GameObject arm1 = GameObject.CreatePrimitive(PrimitiveType.Cube); // куб луча
        arm1.name = "Arm_FR_BL"; // имя
        arm1.transform.SetParent(root, false); // креплю к дрону
        arm1.transform.localRotation = Quaternion.Euler(0f, 45f, 0f); // поворот на 45°
        arm1.transform.localScale = new Vector3(0.9f, 0.04f, 0.05f); // длина 0.9 м
        Object.DestroyImmediate(arm1.GetComponent<Collider>()); // убираю лишний коллайдер
        SetColor(arm1, new Color(0.2f, 0.22f, 0.26f)); // серый цвет

        // второй диагональный луч (повернут на -45°)
        GameObject arm2 = GameObject.CreatePrimitive(PrimitiveType.Cube); // куб второго луча
        arm2.name = "Arm_FL_BR"; // имя
        arm2.transform.SetParent(root, false); // креплю к дрону
        arm2.transform.localRotation = Quaternion.Euler(0f, -45f, 0f); // поворот на -45°
        arm2.transform.localScale = new Vector3(0.9f, 0.04f, 0.05f); // длина 0.9 м
        Object.DestroyImmediate(arm2.GetComponent<Collider>()); // убираю лишний коллайдер
        SetColor(arm2, new Color(0.2f, 0.22f, 0.26f)); // серый цвет

        // 4 мотора/винта по углам лучей: передние оранжевые, задние синие, чтобы сразу видеть, где нос
        float offset = 0.32f; // смещение моторов от центра
        CreateMotor(root, "Motor_FrontLeft", new Vector3(-offset, 0.06f, offset), new Color(1f, 0.35f, 0.1f)); // передний левый
        CreateMotor(root, "Motor_FrontRight", new Vector3(offset, 0.06f, offset), new Color(1f, 0.35f, 0.1f)); // передний правый
        CreateMotor(root, "Motor_BackLeft", new Vector3(-offset, 0.06f, -offset), new Color(0.2f, 0.6f, 1f)); // задний левый
        CreateMotor(root, "Motor_BackRight", new Vector3(offset, 0.06f, -offset), new Color(0.2f, 0.6f, 1f)); // задний правый
    }

    // создаёт один цилиндр-винт без коллайдера
    private static void CreateMotor(Transform parent, string name, Vector3 localPos, Color color)
    {
        GameObject motor = GameObject.CreatePrimitive(PrimitiveType.Cylinder); // плоский цилиндр для винта
        motor.name = name; // имя
        motor.transform.SetParent(parent, false); // креплю к дрону
        motor.transform.localPosition = localPos; // позиция на конце луча
        motor.transform.localScale = new Vector3(0.18f, 0.02f, 0.18f); // плоский диск диаметром 18 см
        Object.DestroyImmediate(motor.GetComponent<Collider>()); // убираю коллайдер
        SetColor(motor, color); // крашу в заданный цвет
    }

    // вспомогательный метод покраски примитива в нужный цвет
    private static void SetColor(GameObject go, Color color)
    {
        Renderer r = go.GetComponent<Renderer>(); // беру Renderer объекта
        if (r != null) // проверка на null
        {
            Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"); // ищу шейдер
            if (s != null) // если найден
            {
                Material m = new Material(s); // создаю материал
                m.color = color; // задаю цвет
                r.material = m; // применяю материал к объекту
            }
        }
    }
}
#endif
