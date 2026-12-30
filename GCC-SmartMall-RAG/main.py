
from dotenv import load_dotenv


load_dotenv()

from fastapi import FastAPI
from app.api.routes import router

app = FastAPI(
    title="GCC SmartMall AI API",
    description="AI-powered customer assistance for GCC SmartMall",
    version="1.0.0"
)

# Register API routes
app.include_router(router, prefix="/api")


@app.get("/")
def home():
    return {
        "message": "GCC SmartMall AI API is running!",
        "status": "success"
    }


@app.get("/health")
def health_check():
    return {
        "status": "healthy",
        "service": "GCC SmartMall RAG"
    }
