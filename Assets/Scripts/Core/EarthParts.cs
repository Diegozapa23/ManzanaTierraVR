namespace ManzanaTierra
{
    /// <summary>
    /// Que es cada particula de la Tierra en cada fase (EarthParticles) y su explicacion
    /// (textos de tierra_capas.html). Se muestra en la tarjeta al seleccionar algo.
    /// </summary>
    public static class EarthParts
    {
        private static readonly string[][][] Parts =
        {
            new[] // 0 planeta
            {
                new[] { "Continente", "Tierra firme: rocas de la corteza continental cubiertas de suelo y vegetación." },
                new[] { "Desierto", "Zonas secas, como el desierto de Atacama en el norte de Chile, el más árido del mundo." },
                new[] { "Hielo", "Casquetes polares y glaciares: guardan cerca del 69 % del agua dulce del planeta." },
                new[] { "Océano", "Agua salada: cubre el 71 % de la superficie y guarda el 97 % del agua de la Tierra." },
                new[] { "Nubes", "Gotitas de agua y cristales de hielo suspendidos en la troposfera." },
                new[] { "Atmósfera", "Delgada capa de gases que, vista desde el espacio, se ve como un halo azul." },
            },
            new[] // 1 atmosfera
            {
                new[] { "Troposfera", "0–12 km. Aquí vivimos y ocurre el clima. La temperatura baja unos 6,5 °C por cada km de altura." },
                new[] { "Estratosfera", "12–50 km. El aire es muy estable; los aviones comerciales vuelan en su parte baja. La temperatura sube con la altura por el ozono." },
                new[] { "Mesosfera", "50–85 km. La capa más fría (cerca de −90 °C). Los meteoros se queman aquí por el roce con el aire." },
                new[] { "Termosfera", "85–600 km. Gas muy enrarecido que puede llegar a más de 1.500 °C, aunque no se sentiría calor porque casi no hay moléculas." },
                new[] { "Exosfera", "600–10.000 km. Los átomos de hidrógeno y helio escapan lentamente al espacio." },
                new[] { "Capa de ozono", "15–35 km, dentro de la estratosfera. El ozono (O<sub>3</sub>) absorbe la mayor parte de la radiación ultravioleta peligrosa." },
                new[] { "Aurora", "Partículas del viento solar guiadas por el campo magnético chocan con el aire cerca de los polos y lo hacen brillar." },
                new[] { "Meteoro", "Fragmento de roca espacial que se quema en la mesosfera: una “estrella fugaz”." },
                new[] { "Estación Espacial Internacional", "Orbita a unos 400 km, dentro de la termosfera, y da una vuelta a la Tierra cada 90 minutos." },
                new[] { "?", "" },
                new[] { "Superficie terrestre", "Continentes vistos bajo la atmósfera." },
                new[] { "Superficie terrestre", "Océanos vistos bajo la atmósfera." },
                new[] { "Interior de la Tierra", "Bajo la superficie están la corteza, el manto y el núcleo. Los verás en detalle en la siguiente fase." },
            },
            new[] // 2 interior
            {
                new[] { "Corteza", "0–35 km bajo los continentes (hasta 70 km bajo los Andes) y 5–10 km bajo los océanos. Rocas como granito y basalto." },
                new[] { "Manto superior", "35–660 km. Incluye la astenosfera, roca sólida pero plástica que fluye muy lentamente y permite moverse a las placas." },
                new[] { "Manto inferior", "660–2.900 km. Roca sólida a altísima presión; su mineral principal es la bridgmanita." },
                new[] { "Núcleo externo", "2.900–5.150 km. Hierro y níquel LÍQUIDOS. Sus corrientes generan el campo magnético terrestre." },
                new[] { "Núcleo interno", "5.150–6.371 km. Esfera SÓLIDA de hierro y níquel a unos 5.200 °C: la enorme presión no deja que se funda." },
                new[] { "Superficie", "La cáscara exterior del planeta, donde vivimos." },
            },
            new[] // 3 placas
            {
                new[] { "Océano Pacífico", "Agua de mar sobre la placa de Nazca." },
                new[] { "Corteza oceánica", "Basalto denso y delgado (5–10 km). Se forma en las dorsales y se destruye en las zonas de subducción." },
                new[] { "Corteza continental", "Granito y otras rocas menos densas, hasta 70 km de espesor bajo los Andes." },
                new[] { "Manto litosférico", "Parte rígida del manto superior que, junto a la corteza, forma la litosfera (las placas)." },
                new[] { "Astenosfera", "Manto caliente y plástico sobre el que se deslizan las placas." },
                new[] { "Magma", "Roca fundida. Bajo los Andes se forma cuando la placa de Nazca, al hundirse, libera agua y funde el manto; en la dorsal sube y crea nuevo fondo oceánico." },
                new[] { "?", "" },
                new[] { "Cordillera de los Andes", "Montañas y volcanes formados por la subducción de la placa de Nazca bajo la Sudamericana." },
                new[] { "Continente sudamericano", "Superficie de la placa Sudamericana." },
            },
            new[] // 4 roca
            {
                new[] { "Cuarzo", "SiO<sub>2</sub>. Gris translúcido, duro (7 en la escala de Mohs). Resiste la erosión y se acumula como arena." },
                new[] { "Feldespato potásico", "KAlSi<sub>3</sub>O<sub>8</sub>. Rosado. Los feldespatos forman más de la mitad de la corteza terrestre." },
                new[] { "Plagioclasa", "(Na,Ca)AlSi<sub>3</sub>O<sub>8</sub>. Feldespato blanco a grisáceo." },
                new[] { "Biotita", "Mica negra rica en hierro y magnesio. Se separa en láminas delgadas." },
                new[] { "Hornblenda", "Anfíbol verde oscuro a negro, rico en hierro y magnesio." },
            },
        };

        // Dato curioso de cada fase.
        private static readonly string[] Facts =
        {
            "La Tierra no es una esfera perfecta: está un poco achatada en los polos por su rotación. El diámetro en el ecuador es unos 43 km mayor que entre los polos.",
            "Si la Tierra fuera del tamaño de una manzana, toda la atmósfera sería más delgada que la piel de la manzana.",
            "Nadie ha llegado al manto. El pozo más profundo, en Kola (Rusia), alcanzó 12,2 km: apenas el 0,2 % del camino al centro.",
            "Por esta subducción, Chile es uno de los países más sísmicos del mundo. El terremoto de Valdivia de 1960 (magnitud 9,5) es el más grande jamás registrado.",
            "Las torres de granito de Torres del Paine se formaron hace unos 12 millones de años como magma que se enfrió bajo la superficie.",
            "La forma de un cristal, como los cubos de sal o los prismas de cuarzo, refleja el orden de sus átomos.",
            "El hierro del núcleo y el oxígeno que respiras se fabricaron dentro de estrellas que explotaron antes de que naciera el Sol.",
        };

        private static readonly string[] ElementText =
        {
            "El elemento más abundante de la corteza (46 %): está en casi todos los minerales.",
            "Segundo elemento de la corteza (28 %). Junto al oxígeno forma los silicatos.",
            "Abundante en el manto, en minerales como el olivino.",
            "El elemento más abundante de la Tierra en masa (32 %). Forma casi todo el núcleo.",
            "Forma la calcita de las calizas, el mármol y las conchas.",
            "Base de la vida. En las rocas aparece en los carbonatos y el diamante.",
            "Abundante en el agua de mar y en la sal (halita).",
            "Junto al sodio forma la sal común.",
        };

        private static readonly string[] MineralName = { "cuarzo (SiO<sub>2</sub>)", "olivino (Mg<sub>2</sub>SiO<sub>4</sub>)", "calcita (CaCO<sub>3</sub>)", "halita, la sal común (NaCl)", "hematita (Fe<sub>2</sub>O<sub>3</sub>)" };
        private static readonly string[] MineralText =
        {
            "Cada silicio está unido a 4 oxígenos formando un tetraedro: una red 3D muy resistente.",
            "Tetraedros de SiO<sub>4</sub> sueltos unidos por átomos de magnesio. Es el mineral más común del manto superior.",
            "Capas de calcio alternadas con grupos carbonato (CO<sub>3</sub>). Forma la caliza y el mármol.",
            "Red cúbica: cada sodio rodeado por 6 cloros y cada cloro por 6 sodios. Por eso la sal forma cubitos.",
            "Hierro oxidado ordenado en un cristal. Da el color rojo a muchos suelos y a Marte.",
        };

        /// <summary>Texto de la tarjeta de la particula idx en esta fase.</summary>
        public static string Card(AppleParticles.Layout lay, int level, int part, int idx)
        {
            var sb = new System.Text.StringBuilder();
            if (level >= 5 && lay != null && lay.element != null)
            {
                int e = part;
                int m = idx >= 0 && lay.mineral != null ? lay.mineral[idx] : 0;
                sb.Append("<b>").Append(EarthParticles.ElementName[e]).Append(" (").Append(EarthParticles.ElementSymbol[e]).Append(")</b>\n<size=68%>");
                sb.Append(ElementText[e]);
                sb.Append("\n\n<color=#6FC3FF><b>Su átomo:</b></color>\nZ = ").Append(EarthParticles.ElementZ[e]).Append(": ")
                  .Append(EarthParticles.ElementZ[e]).Append(" protones y ").Append(EarthParticles.ElementZ[e]).Append(" electrones en capas ")
                  .Append(EarthParticles.ElementShells[e]).Append('.');
                sb.Append("\n\n<color=#FFB347><b>").Append(level == 5 ? "Está en un cristal de " : "Venía de un cristal de ").Append(MineralName[m]).Append(":</b></color>\n")
                  .Append(MineralText[m]);
                sb.Append("</size>");
                return sb.ToString();
            }
            string name = "?", what = "";
            if (level >= 0 && level < Parts.Length && part >= 0 && part < Parts[level].Length)
            { name = Parts[level][part][0]; what = Parts[level][part][1]; }
            sb.Append("<b>").Append(name).Append("</b>\n<size=68%>").Append(what);
            if (level >= 0 && level < Facts.Length)
                sb.Append("\n\n<color=#6FC3FF><b>¿Sabías que...?</b></color>\n").Append(Facts[level]);
            sb.Append("</size>");
            return sb.ToString();
        }
    }
}
