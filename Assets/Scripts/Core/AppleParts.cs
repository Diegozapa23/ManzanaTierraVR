namespace ManzanaTierra
{
    /// <summary>
    /// Que es cada particula de la manzana en cada fase (AppleParticles.Layout.part) y su
    /// explicacion: que es, como esta en esta manzana y un dato curioso. Se muestra en la
    /// tarjeta al seleccionar algo en la manzana.
    /// </summary>
    public static class AppleParts
    {
        // Nivel 3 (moleculas): tipos.
        public const byte MolWater = 0, MolFructose = 1, MolGlucose = 2, MolPotassium = 3, MolNitrate = 4, MolPhosphate = 5;

        public struct Info
        {
            public string name, what, apple, fact;
            public Info(string name, string what, string apple, string fact)
            { this.name = name; this.what = what; this.apple = apple; this.fact = fact; }
        }

        private static readonly Info[][] Parts =
        {
            // 0: manzana entera
            new[]
            {
                new Info("Piel (cáscara)",
                    "La capa de afuera, muy delgada: menos de un milímetro.",
                    "Protege la pulpa del sol, los golpes, los insectos y los hongos. Tiene una cera natural que la hace brillar y evita que se seque.",
                    "El rojo viene de pigmentos llamados antocianinas, que se forman con la luz: el lado que miraba al sol es más rojo."),
                new Info("Pulpa",
                    "La parte carnosa y jugosa que nos comemos.",
                    "Es casi 85 % agua; el resto son azúcares (fructosa, glucosa y sacarosa), fibra como la pectina, vitamina C y potasio.",
                    "Se pone café al cortarla porque una enzima reacciona con el oxígeno del aire. Unas gotas de limón lo frenan."),
                new Info("Tallo (pedúnculo)",
                    "El cabito que une la manzana con la rama del árbol.",
                    "Por dentro tiene tubitos (xilema y floema) que le llevaban agua, minerales y azúcares mientras crecía.",
                    "Cuando la manzana madura se forma una capa de células en la base del tallo que la deja caer."),
                new Info("Hoja",
                    "La fábrica de alimento del manzano.",
                    "Con luz, agua y dióxido de carbono hace la fotosíntesis y fabrica los azúcares que viajan hasta la manzana.",
                    "Un manzano necesita entre 30 y 50 hojas para alimentar bien a una sola manzana."),
            },
            // 1: corte
            new[]
            {
                new Info("Piel (epidermis)",
                    "Una sola capa de células muy apretadas, cubierta por una cutícula de cera.",
                    "Es la barrera que mantiene el jugo adentro y los microbios afuera.",
                    "Gran parte de la fibra y de los antioxidantes de la manzana está en la piel o justo debajo."),
                new Info("Pulpa",
                    "Tejido de células grandes llenas de jugo (se llama parénquima).",
                    "Entre sus células quedan espacios con aire. Por eso la manzana flota en el agua.",
                    "Cerca de una cuarta parte del volumen de una manzana es aire."),
                new Info("Tallo",
                    "El pedúnculo visto por dentro.",
                    "Sus tubitos siguen dentro de la manzana y llegan hasta el corazón.",
                    "El tallo era el cabito de la flor de la que nació la manzana."),
                new Info("Hoja",
                    "La hoja sigue unida al tallo.",
                    "Con la luz del sol fabricó los azúcares que hoy endulzan la pulpa.",
                    "Las hojas del manzano tienen el borde con dientecitos (borde aserrado)."),
                new Info("Semilla",
                    "El \"bebé\" del manzano, dentro de una cubierta café y dura.",
                    "Una manzana suele tener de 5 a 10 semillas, guardadas en las cámaras del centro.",
                    "Si plantas una semilla, el árbol que nace da manzanas distintas a la manzana de la que salió."),
                new Info("Lóculo (cámara de semillas)",
                    "Una cámara pequeña con paredes delgadas como papel.",
                    "La manzana tiene 5 lóculos ordenados como una estrella; en cada uno hay semillas.",
                    "Si cortas la manzana de lado (no de arriba abajo) verás la estrella de 5 puntas."),
                new Info("Haz central",
                    "El conducto que baja del tallo hacia el centro.",
                    "Por aquí llegaban el agua y los azúcares hasta el corazón y las semillas.",
                    "Es la continuación del tallo dentro de la fruta."),
                new Info("Corazón (carpelo)",
                    "La parte dura del centro que rodea a las semillas.",
                    "Viene del ovario de la flor del manzano; la pulpa creció a su alrededor.",
                    "La manzana es un \"falso fruto\": casi toda la pulpa viene de la base de la flor, no del ovario."),
                new Info("Haz vascular",
                    "Hilos de tubitos que recorren la pulpa.",
                    "Hay 10 haces principales que forman un anillo alrededor del corazón y reparten agua y azúcar.",
                    "Al morder una manzana a veces se ven como puntitos verdes en la pulpa."),
            },
            // 2: celulas
            new[]
            {
                new Info("Pared celular",
                    "Una caja firme de celulosa y pectina que rodea a cada célula vegetal.",
                    "Hace que la manzana sea crujiente. Si madura demasiado, la pectina se ablanda y la pulpa se pone harinosa.",
                    "La celulosa es la molécula orgánica más abundante de la Tierra."),
                new Info("Vacuola",
                    "Una gran bolsa de líquido dentro de la célula.",
                    "Guarda el jugo: agua, azúcares y ácido málico, que da el sabor ácido. Ocupa casi toda la célula.",
                    "Al llenarse de agua empuja la pared y mantiene firme la manzana, como un globo inflado."),
                new Info("Núcleo",
                    "El centro de control de la célula.",
                    "Guarda el ADN del manzano: las instrucciones para formar cada parte de la manzana.",
                    "El ADN del manzano tiene unos 57.000 genes; el de las personas, unos 20.000."),
                new Info("Nucléolo",
                    "Una zona más oscura dentro del núcleo.",
                    "Fabrica las piezas de los ribosomas, que construyen las proteínas y enzimas de la manzana.",
                    "Una célula muy activa puede tener nucléolos más grandes."),
                new Info("Mitocondria",
                    "La central de energía de la célula.",
                    "Usa azúcar y oxígeno para producir energía (ATP). Aunque ya no esté en el árbol, ¡la manzana sigue respirando!",
                    "Por eso las manzanas se guardan en frío: respiran más lento y duran más."),
                new Info("Plastidio",
                    "Un orgánulo que fabrica o guarda sustancias.",
                    "En la manzana verde guarda almidón; al madurar, el almidón se convierte en azúcar y se pone más dulce.",
                    "Los cloroplastos, que hacen la fotosíntesis en las hojas, son un tipo de plastidio."),
                new Info("Citoplasma y membrana",
                    "Líquido gelatinoso donde flotan los orgánulos, rodeado por una membrana.",
                    "La membrana decide qué entra y qué sale de la célula, como una puerta con guardia.",
                    "Una manzana tiene millones de células y cada una mide unos 0,2 mm: más que el grosor de un pelo."),
            },
            // 3: moleculas
            new[]
            {
                new Info("Agua  H<sub>2</sub>O",
                    "Un átomo de oxígeno unido a dos de hidrógeno.",
                    "Es la molécula más común: cerca del 85 % de la manzana es agua.",
                    "Una manzana mediana tiene más o menos medio vaso de agua (unos 150 ml)."),
                new Info("Fructosa  C<sub>6</sub>H<sub>12</sub>O<sub>6</sub>",
                    "Un azúcar sencillo formado por 24 átomos.",
                    "Es el azúcar más abundante de la manzana y el que más la endulza.",
                    "La fructosa es más dulce que el azúcar de mesa."),
                new Info("Glucosa  C<sub>6</sub>H<sub>12</sub>O<sub>6</sub>",
                    "Otro azúcar con los mismos átomos que la fructosa, pero ordenados de otra forma.",
                    "Las células de la manzana la queman en sus mitocondrias para tener energía.",
                    "Las moléculas con los mismos átomos en distinto orden se llaman isómeros."),
                new Info("Ion potasio  K<sup>+</sup>",
                    "Un átomo de potasio que perdió un electrón y quedó con carga positiva.",
                    "Es el mineral que más tiene la manzana; ayuda a que el agua entre en las células.",
                    "En tu cuerpo, el potasio ayuda a que funcionen los nervios y el corazón."),
                new Info("Nitrógeno (nitrato)",
                    "Nitrógeno unido a oxígenos, como lo toma la planta del suelo.",
                    "El manzano lo usa para fabricar proteínas y ADN.",
                    "El 78 % del aire es nitrógeno, pero las plantas no pueden tomarlo directo del aire."),
                new Info("Fosfato",
                    "Un átomo de fósforo rodeado de oxígenos.",
                    "Forma parte del ADN, de las membranas y del ATP, la molécula de energía.",
                    "Los abonos llevan fósforo para que los árboles den más fruta."),
            },
            // 4: atomos
            new[]
            {
                new Info("Hidrógeno  H",
                    "El átomo más simple: 1 protón y 1 electrón.",
                    "Casi 2 de cada 3 átomos de la manzana son hidrógeno, porque cada molécula de agua tiene dos.",
                    "Es el elemento más abundante del universo: las estrellas están hechas sobre todo de hidrógeno."),
                new Info("Oxígeno  O",
                    "Un átomo con 8 protones.",
                    "Está en el agua y en los azúcares. Hay menos que de hidrógeno, pero da más de tres cuartas partes del peso de la manzana.",
                    "Un átomo de oxígeno pesa 16 veces más que uno de hidrógeno."),
                new Info("Carbono  C",
                    "Un átomo con 6 protones que puede unirse a otros 4 átomos.",
                    "Es el esqueleto de los azúcares, la fibra y las proteínas de la manzana.",
                    "El carbono de tu manzana venía del aire: la hoja lo tomó como dióxido de carbono."),
                new Info("Nitrógeno  N",
                    "Un átomo con 7 protones.",
                    "Está en las proteínas y en el ADN de cada célula.",
                    "Algunas plantas, como los porotos, tienen bacterias que atrapan nitrógeno del aire; el manzano no."),
                new Info("Potasio  K",
                    "Un átomo metálico con 19 protones.",
                    "Una manzana mediana tiene unos 200 mg de potasio.",
                    "El potasio puro reacciona tan fuerte con el agua que se enciende; en la manzana está tranquilo como ion K<sup>+</sup>."),
                new Info("Fósforo  P",
                    "Un átomo con 15 protones.",
                    "Está en el ADN y en el ATP de cada célula de la manzana.",
                    "Lo descubrió en 1669 un alquimista que buscaba oro."),
            },
            // 5: dentro del atomo
            new[]
            {
                new Info("Protón  p<sup>+</sup>",
                    "Una partícula del núcleo con carga positiva.",
                    "Cada átomo de carbono de tu manzana tiene 6 protones: el número de protones decide qué elemento es.",
                    "Un protón está hecho de 3 partículas aún más pequeñas llamadas quarks."),
                new Info("Neutrón  n<sup>0</sup>",
                    "Una partícula del núcleo sin carga.",
                    "El carbono común tiene 6 neutrones; un poquito tiene 8 (carbono-14), y sirve para calcular la edad de los fósiles.",
                    "Protones y neutrones pesan casi 2.000 veces más que un electrón."),
                new Info("Electrón  e<sup>-</sup>",
                    "Una partícula muy ligera con carga negativa.",
                    "Los electrones de afuera son los que unen los átomos y forman el agua y los azúcares de la manzana.",
                    "El átomo es casi todo vacío: si el núcleo fuera una canica, los electrones andarían a un estadio de distancia."),
                new Info("Orbital 1s",
                    "La nube más cercana al núcleo.",
                    "Aquí están 2 de los 6 electrones del carbono.",
                    "Un orbital no es un camino: muestra dónde es más probable encontrar al electrón."),
                new Info("Orbital 2s",
                    "La segunda capa: una esfera más grande.",
                    "Aquí andan 2 electrones del carbono.",
                    "Cuanto más lejos del núcleo, más energía tiene el electrón."),
                new Info("Orbital 2p",
                    "La segunda capa con forma de lóbulos, como un 8.",
                    "Aquí están los otros 2 electrones; con ellos el carbono forma sus uniones.",
                    "Los orbitales 2s y 2p se mezclan para que el carbono pueda hacer 4 uniones, como en los azúcares."),
            },
        };

        public static Info Get(int level, int part)
        {
            if (level < 0 || level >= Parts.Length) return new Info("?", "", "", "");
            var set = Parts[level];
            if (part < 0 || part >= set.Length) return new Info("?", "", "", "");
            return set[part];
        }

        /// <summary>Texto de la tarjeta: nombre, que es, en tu manzana y dato curioso.</summary>
        public static string Card(int level, int part, int width = 46)
        {
            Info i = Get(level, part);
            var sb = new System.Text.StringBuilder();
            sb.Append("<b>").Append(i.name).Append("</b>\n<size=68%>");
            // width 0 = sin cortes manuales (la tarjeta de la vista ajusta sola) y colores para fondo oscuro.
            System.Func<string, string> W = t => width > 0 ? Wrap(t, width) : t;
            string red = width > 0 ? "#B3261E" : "#FF7B6E", blue = width > 0 ? "#1F6FB2" : "#6FC3FF";
            sb.Append(W(i.what));
            if (!string.IsNullOrEmpty(i.apple))
                sb.Append("\n\n<color=" + red + "><b>En tu manzana:</b></color>\n").Append(W(i.apple));
            if (!string.IsNullOrEmpty(i.fact))
                sb.Append("\n\n<color=" + blue + "><b>¿Sabías que...?</b></color>\n").Append(W(i.fact));
            sb.Append("</size>");
            return sb.ToString();
        }

        /// <summary>Corta un texto en lineas de unos n caracteres (las etiquetas no hacen ajuste de linea).</summary>
        public static string Wrap(string text, int n)
        {
            var sb = new System.Text.StringBuilder();
            int line = 0;
            foreach (var w in text.Split(' '))
            {
                // Las etiquetas <sub>/<sup> no ocupan espacio visible.
                int len = System.Text.RegularExpressions.Regex.Replace(w, "<[^>]+>", "").Length;
                if (line > 0 && line + 1 + len > n) { sb.Append('\n'); line = 0; }
                else if (line > 0) { sb.Append(' '); line++; }
                sb.Append(w);
                line += len;
            }
            return sb.ToString();
        }
    }
}
