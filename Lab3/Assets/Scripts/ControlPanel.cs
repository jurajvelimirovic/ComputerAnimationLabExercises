using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.UIElements;
using Image = UnityEngine.UI.Image;
using Slider = UnityEngine.UI.Slider;

public class ControlPanel : MonoBehaviour
{
    public GameObject LSystemProducer;
    public GameObject LSystemRenderer;

    string Axiom;
    string[] Rules = { "", "", "", "" };
    float[] ProbabilityFactors = { 1, 1, 1, 1 };
    int Angle = 25;
    int Iterations = 4;
    float Thickness = 1;
    float Slope = 0.95f;
    float Length = 0.15f;

    public Texture2D StemTexture;
    public Texture2D LeafTexture;

    //

    public GameObject AxiomInput;
    public GameObject Rule1Input;
    public GameObject Rule2Input;
    public GameObject Rule3Input;
    public GameObject Rule4Input;

    public GameObject P1Input;
    public GameObject P2Input;
    public GameObject P3Input;
    public GameObject P4Input;

    public GameObject AngleInput;
    public GameObject IterationsInput;
    public GameObject ThicknessInput;
    public GameObject SlopeInput;

    public GameObject P1Display;
    public GameObject P2Display;
    public GameObject P3Display;
    public GameObject P4Display;

    public GameObject AngleDisplay;
    public GameObject IterationsDisplay;
    public GameObject ThicknessDisplay;
    public GameObject SlopeDisplay;

    public GameObject StemTextureDisplay;
    public GameObject LeafTextureDisplay;

    public void Start()
    {
        LoadConfig();
    }

    public void Update()
    {
        // Update variables from input fields

        Axiom = AxiomInput.GetComponent<TMP_InputField>().text;

        Rules[0] = Rule1Input.GetComponent<TMP_InputField>().text;
        Rules[1] = Rule2Input.GetComponent<TMP_InputField>().text;
        Rules[2] = Rule3Input.GetComponent<TMP_InputField>().text;
        Rules[3] = Rule4Input.GetComponent<TMP_InputField>().text;

        ProbabilityFactors[0] = P1Input.GetComponent<Slider>().value;
        ProbabilityFactors[1] = P2Input.GetComponent<Slider>().value;
        ProbabilityFactors[2] = P3Input.GetComponent<Slider>().value;
        ProbabilityFactors[3] = P4Input.GetComponent<Slider>().value;

        Angle = (int)AngleInput.GetComponent<Slider>().value;
        Iterations = (int)IterationsInput.GetComponent<Slider>().value;
        Thickness = ThicknessInput.GetComponent<Slider>().value;
        Slope = SlopeInput.GetComponent<Slider>().value;

        // Update displays from variables

        P1Display.GetComponent<TMP_Text>().text = ProbabilityFactors[0].ToString("F2");
        P2Display.GetComponent<TMP_Text>().text = ProbabilityFactors[1].ToString("F2");
        P3Display.GetComponent<TMP_Text>().text = ProbabilityFactors[2].ToString("F2");
        P4Display.GetComponent<TMP_Text>().text = ProbabilityFactors[3].ToString("F2");

        AngleDisplay.GetComponent<TMP_Text>().text = Angle.ToString();
        IterationsDisplay.GetComponent<TMP_Text>().text = Iterations.ToString();
        ThicknessDisplay.GetComponent<TMP_Text>().text = Thickness.ToString("F2");
        SlopeDisplay.GetComponent<TMP_Text>().text = Slope.ToString("F2");

        StemTextureDisplay.GetComponent<RawImage>().texture = StemTexture;
        LeafTextureDisplay.GetComponent<RawImage>().texture = LeafTexture;

        // Update L-system rendering
        LSystemRenderer renderer = LSystemRenderer.GetComponent<LSystemRenderer>();
        renderer.rotationAngle = Angle;
        renderer.stemThickness = Thickness;
        renderer.loopThicknessRatio = Slope;
        renderer.lengthUnit = Length;

        renderer.StemTexture = StemTexture;
        renderer.LeafTexture = LeafTexture;
    }

    public void LoadConfig()
    {
        Axiom = PlayerPrefs.GetString("Axiom", "X");
        Rules[0] = PlayerPrefs.GetString("Rule1", "X=F-[[X]+X]+F[+FX]-X");
        Rules[1] = PlayerPrefs.GetString("Rule2", "F=FF");
        Rules[2] = PlayerPrefs.GetString("Rule3", "");
        Rules[3] = PlayerPrefs.GetString("Rule4", "");
        ProbabilityFactors[0] = PlayerPrefs.GetFloat("P1", 1f);
        ProbabilityFactors[1] = PlayerPrefs.GetFloat("P2", 1f);
        ProbabilityFactors[2] = PlayerPrefs.GetFloat("P3", 1f);
        ProbabilityFactors[3] = PlayerPrefs.GetFloat("P4", 1f);
        Angle = PlayerPrefs.GetInt("Angle", 17);
        Iterations = PlayerPrefs.GetInt("Iterations", 4);
        Thickness = PlayerPrefs.GetFloat("Thickness", 0.15f);
        Slope = PlayerPrefs.GetFloat("Slope", 0.95f);

        Rule1Input.GetComponent<TMP_InputField>().text = Rules[0];
        Rule2Input.GetComponent<TMP_InputField>().text = Rules[1];
        Rule3Input.GetComponent<TMP_InputField>().text = Rules[2];
        Rule4Input.GetComponent<TMP_InputField>().text = Rules[3];
        AxiomInput.GetComponent<TMP_InputField>().text = Axiom;
        P1Input.GetComponent<Slider>().value = ProbabilityFactors[0];
        P2Input.GetComponent<Slider>().value = ProbabilityFactors[1];
        P3Input.GetComponent<Slider>().value = ProbabilityFactors[2];
        P4Input.GetComponent<Slider>().value = ProbabilityFactors[3];
        AngleInput.GetComponent<Slider>().value = Angle;
        IterationsInput.GetComponent<Slider>().value = Iterations;
        ThicknessInput.GetComponent<Slider>().value = Thickness;
        SlopeInput.GetComponent<Slider>().value = Slope;
    }

    public void SaveConfig()
    {
        PlayerPrefs.SetString("Axiom", Axiom);
        PlayerPrefs.SetString("Rule1", Rules[0]);
        PlayerPrefs.SetString("Rule2", Rules[1]);
        PlayerPrefs.SetString("Rule3", Rules[2]);
        PlayerPrefs.SetString("Rule4", Rules[3]);
        PlayerPrefs.SetFloat("P1", ProbabilityFactors[0]);
        PlayerPrefs.SetFloat("P2", ProbabilityFactors[1]);
        PlayerPrefs.SetFloat("P3", ProbabilityFactors[2]);
        PlayerPrefs.SetFloat("P4", ProbabilityFactors[3]);
        PlayerPrefs.SetInt("Angle", Angle);
        PlayerPrefs.SetInt("Iterations", Iterations);
        PlayerPrefs.SetFloat("Thickness", Thickness);
        PlayerPrefs.SetFloat("Slope", Slope);
    }

    public void OnClickGenerate()
    {
        LSystemProducer.GetComponent<LSystemProducer>().SolveAndRenderLSystem(
            "X",
            Rules,
            ProbabilityFactors,
            Iterations,
            215
        );

        // Save the current settings
        SaveConfig();
    }
}
