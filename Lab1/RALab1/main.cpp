#include <vector>
#include <string>
#include <fstream>
#include <stdexcept>

#include <GL/glut.h>
#include <assimp/Importer.hpp>
#include <assimp/scene.h>
#include <assimp/postprocess.h>
#include <glm/glm.hpp>

GLfloat light_diffuse[] = { 1.0, 0.0, 0.0, 1.0 };
GLfloat light_position[] = { 2.0, 2.0, 2.0, 0.0 };
GLuint width = 800, height = 800;

glm::vec3 initialOrientation = glm::vec3(0.0f, -1.0f, 0.0f);

const std::string model = "./frog.obj";
const std::string curve = "./curve.csv";

struct Face3D {
	glm::vec3 v1, v2, v3;
    glm::vec3 normal;
};

void display();
void idle();

float timeSinceStart = 0.0f;
float timeLastFrame = 0.0f;
float t = 0.0f;
float speed = 0.008f;

Assimp::Importer importer;

std::vector<Face3D> loadModel(std::string path) {
    std::vector<Face3D> triangles;

    Assimp::Importer importer;

    const auto scene = importer.ReadFile(path, aiProcess_Triangulate | aiProcess_JoinIdenticalVertices | aiProcess_GenNormals);
    if (scene == nullptr) {
        throw std::runtime_error("Failed to load model or no meshes found.");
	}

    if (scene->mNumMeshes == 0) {
        throw std::runtime_error("No meshes found in the model.");
	}

    // Import only the first mesh
    aiMesh* mesh = scene->mMeshes[0];

    std::vector<glm::vec3> points;
    std::vector<int> indices;

    for (int i = 0; i < mesh->mNumVertices; i++) {
        glm::vec3 point;
        point.x = mesh->mVertices[i].x;
        point.y = mesh->mVertices[i].y;
        point.z = mesh->mVertices[i].z;

		points.push_back(point);
	}

    for (int i = 0; i < mesh->mNumFaces; i++) {
        Face3D face;
        auto& f = mesh->mFaces[i];
		face.v1 = points[f.mIndices[0]];
		face.v2 = points[f.mIndices[1]];
		face.v3 = points[f.mIndices[2]];
		face.normal.x = mesh->mNormals[f.mIndices[0]].x;
		face.normal.y = mesh->mNormals[f.mIndices[0]].y;
		face.normal.z = mesh->mNormals[f.mIndices[0]].z;
		triangles.push_back(face);
    }

    return triangles;
}

std::vector<glm::vec3> loadCurve(std::string path) {
    std::vector<glm::vec3> points;

	std::ifstream curveFile(path);
    if (!curveFile.is_open()) {
        throw std::runtime_error("Failed to open curve file.");
	}

    while (curveFile) {
        glm::vec3 point;
        char comma; // Skip over the commas
        curveFile >> point.x >> comma >> point.y >> comma >> point.z >> comma;
        points.push_back(point);
	}

    return points;
}

std::vector<Face3D> modelFaces;
std::vector<glm::vec3> curvePoints;

int main(int argc, char** argv) {
    modelFaces = loadModel(model);
	curvePoints = loadCurve(curve);

    glutInit(&argc, argv);
    glutInitDisplayMode(GLUT_DOUBLE);
    glutInitWindowSize(width, height);
    glutInitWindowPosition(0, 0);
    glutCreateWindow("Prva laboratorijska vjezba");
    glutDisplayFunc(display);
    glutIdleFunc(idle);

    glLightfv(GL_LIGHT0, GL_DIFFUSE, light_diffuse);
    glLightfv(GL_LIGHT0, GL_POSITION, light_position);
    
    glEnable(GL_LIGHT0);
    glEnable(GL_LIGHTING);
    glEnable(GL_DEPTH_TEST);

    glutMainLoop();
    return 0;
}

glm::vec3 modelPosition = glm::vec3(0.0f, 0.0f, 0.0f);
glm::vec3 modelRotationAxis = glm::vec3(0.0f, 0.0f, 0.0f);
float modelRotationAngle = 0.0f;

glm::vec3 getSplineValue(float t);
glm::vec3 getSplineTangent(float t);

void display() {
    glClearColor(0.0f, 0.0f, 0.0f, 0.0f);
    glClear(GL_COLOR_BUFFER_BIT | GL_DEPTH_BUFFER_BIT);

    glMatrixMode(GL_MODELVIEW);
    glPushMatrix();

	glTranslatef(modelPosition.x, modelPosition.y, modelPosition.z);
    glRotatef(modelRotationAngle, modelRotationAxis.x, modelRotationAxis.y, modelRotationAxis.z);
    glScalef(0.1f, 0.1f, 0.1f);

    glBegin(GL_TRIANGLES);
    for (auto& face : modelFaces) {
        glNormal3f(face.normal.x, face.normal.y, face.normal.z);
        glVertex3f(face.v1.x, face.v1.y, face.v1.z);
		glVertex3f(face.v2.x, face.v2.y, face.v2.z);
		glVertex3f(face.v3.x, face.v3.y, face.v3.z);
	}
    glEnd();

    glPopMatrix();
    glPushMatrix();

    glBegin(GL_LINE_STRIP);
	glLineWidth(5.0f);
    glColor3f(0, 1.0, 0);
    for (auto& point : curvePoints) {
		glVertex3f(point.x, point.y, point.z);
    }
    glEnd();

    glPopMatrix();
    glPushMatrix();

    glBegin(GL_LINE_STRIP);
    glLineWidth(20.0f);
    glColor3f(0, 1.0, 0);
    for (float i = 0; i < curvePoints.size() - 3; i += 0.1) {
		auto point = getSplineValue(i);
        glVertex3f(point.x, point.y, point.z);
    }
    glEnd();

    glPopMatrix();
    glPushMatrix();

	auto loc = getSplineValue(t);
	auto tan = getSplineTangent(t);
	auto lineEnd = loc + tan;

	glBegin(GL_LINES);
    glLineWidth(20.0f);
    glVertex3f(loc.x, loc.y, loc.z);
    glVertex3f(lineEnd.x, lineEnd.y, lineEnd.z);
    glEnd();

    glPopMatrix();
    glutSwapBuffers();
}

glm::vec3 getSplineValue(float t) {
	int i_seg = floor(t); // Which segment
	float t_seg = fmod(t, 1);   // Where in the segment [0,1]

    glm::vec3 p0 = curvePoints[(i_seg + curvePoints.size()) % curvePoints.size()];
    glm::vec3 p1 = curvePoints[(i_seg + 1) % curvePoints.size()];
    glm::vec3 p2 = curvePoints[(i_seg + 2) % curvePoints.size()];
    glm::vec3 p3 = curvePoints[(i_seg + 3) % curvePoints.size()];

    glm::vec4 T = glm::vec4(t_seg * t_seg * t_seg, t_seg * t_seg, t_seg, 1) * 0.167f;
    glm::mat4 M = glm::mat4(
        -1,  3, -3,  1,
         3, -6,  3,  0,
        -3,  0,  3,  0,
         1,  4,  1,  0
	);
    glm::mat4 P = glm::mat4x3(p0, p1, p2, p3);

    return P * M * T;
}

glm::vec3 getSplineTangent(float t) {
    int i_seg = floor(t);
    float t_seg = fmod(t, 1);

    glm::vec3 p0 = curvePoints[(i_seg + curvePoints.size()) % curvePoints.size()];
    glm::vec3 p1 = curvePoints[(i_seg + 1) % curvePoints.size()];
    glm::vec3 p2 = curvePoints[(i_seg + 2) % curvePoints.size()];
    glm::vec3 p3 = curvePoints[(i_seg + 3) % curvePoints.size()];

    glm::vec3 T = glm::vec3(t_seg * t_seg, t_seg, 1) * 0.5f;
    glm::mat3x4 M = glm::mat3x4(
        -1,  3, -3,  1,
         2, -4,  2,  0,
        -1,  0,  1,  0
    );
    glm::mat4 P = glm::mat4x3(p0, p1, p2, p3);

	return glm::normalize(P * M * T);
}

glm::vec3 getAxisFromTargetAndStartingRot(glm::vec3 target, glm::vec3 starting) {
    return glm::vec3(
		starting.y * target.z - target.y * starting.z,
        -(starting.x * target.z - target.x * starting.z),
		starting.x * target.y - starting.y * target.x
    );
}

float getAngleFromTargetAndStartingRot(glm::vec3 target, glm::vec3 starting) {
    return acos(glm::dot(target, starting) / (glm::length(target) * glm::length(starting)));
}

void idle() {
    timeSinceStart = (float)glutGet(GLUT_ELAPSED_TIME) / 1000;
    float delta = timeSinceStart - timeLastFrame;

	timeLastFrame = timeSinceStart;

    modelPosition = getSplineValue(t);

	glm::vec3 target = getSplineTangent(t);
	modelRotationAxis = getAxisFromTargetAndStartingRot(target, initialOrientation);
	modelRotationAngle = glm::degrees(getAngleFromTargetAndStartingRot(target, initialOrientation));

	t += speed;
    if (t >= curvePoints.size() - 3) {
        t = 0.0f; // Loop back to the first curve
    }

    glMatrixMode(GL_PROJECTION);
    glLoadIdentity();
    gluPerspective(60.0, 1.0, 1.0, 100.0);
    gluLookAt(
        5 * cos(timeSinceStart * 0.2), 5 * sin(timeSinceStart * 0.2), 0,  // Camera position
        0.0, 0.0, 3.0,  // Look position
        0.0, 0.0, 1.0    // Up vector
    );


	glutPostRedisplay();
}