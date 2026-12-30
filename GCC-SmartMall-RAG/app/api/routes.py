
import os
import logging
import tempfile

from pathlib import Path
from enum import Enum

from pydantic import BaseModel, Field
from fastapi import (
    APIRouter,
    HTTPException,
    UploadFile,
    File,
    Form
)

from app.rag.answer_generator import generate_answer
from app.rag.document_loader import load_pdf
from app.rag.text_splitter import split_documents
from app.rag.vector_store import store_documents, ALLOWED_NAMESPACES


# --------------------------------------------------
# LOGGING CONFIGURATION
# --------------------------------------------------

logger = logging.getLogger(__name__)

router = APIRouter()


# --------------------------------------------------
# REQUEST MODELS
# --------------------------------------------------

class QuestionRequest(BaseModel):
    question: str = Field(
        ...,
        min_length=1,
        description="Question asked by the SmartMall visitor"
    )


class DocumentNamespace(str, Enum):
    policies = "policies"
    guides = "guides"
    mall_info = "mall-info"
    security = "security"


# --------------------------------------------------
# RAG API HEALTH CHECK
# --------------------------------------------------

@router.get("/health")
def rag_health_check():

    return {
        "status": "healthy",
        "service": "GCC SmartMall RAG",
        "openai_key_configured": bool(
            os.getenv("OPENAI_API_KEY")
        ),
        "pinecone_key_configured": bool(
            os.getenv("PINECONE_API_KEY")
        )
    }


# --------------------------------------------------
# ASK QUESTION
# --------------------------------------------------

@router.post("/ask")
def ask_question(request: QuestionRequest):

    question = request.question.strip()

    if not question:
        raise HTTPException(
            status_code=400,
            detail="Question cannot be empty."
        )

    try:

        logger.info(
            "Received RAG question: %s",
            question
        )

        answer = generate_answer(question)

        logger.info(
            "RAG answer generated successfully."
        )

        return {
            "question": question,
            "answer": answer
        }

    except Exception:

        # Print the complete traceback in terminal
        logger.exception(
            "Error occurred while generating RAG answer."
        )

        raise HTTPException(
            status_code=500,
            detail="Unable to generate an AI answer. Check server logs for details."
        )


# --------------------------------------------------
# UPLOAD PDF
# --------------------------------------------------

@router.post("/upload-pdf")
def upload_pdf(
    file: UploadFile = File(...),
    namespace: DocumentNamespace = Form(...),
    title: str = Form(None)
):

    temp_path = None

    try:

        # Validate filename
        if not file.filename:
            raise HTTPException(
                status_code=400,
                detail="Filename is required."
            )

        # Validate PDF extension
        if Path(file.filename).suffix.lower() != ".pdf":
            raise HTTPException(
                status_code=400,
                detail="Only PDF files are allowed."
            )

        # Validate namespace
        if namespace.value not in ALLOWED_NAMESPACES:
            raise HTTPException(
                status_code=400,
                detail=(
                    f"Invalid namespace. Allowed: "
                    f"{sorted(ALLOWED_NAMESPACES)}"
                )
            )

        # Read uploaded file
        file_content = file.file.read()

        # Validate file size (10 MB)
        max_file_size = 10 * 1024 * 1024

        if len(file_content) > max_file_size:
            raise HTTPException(
                status_code=413,
                detail="PDF file must be 10 MB or smaller."
            )

        # Validate PDF signature
        if not file_content.startswith(b"%PDF-"):
            raise HTTPException(
                status_code=400,
                detail="Invalid PDF file."
            )

        # Generate document title
        document_title = (
            title.strip()
            if title and title.strip()
            else Path(file.filename).stem
        )

        logger.info(
            "Starting PDF upload: %s | Namespace: %s",
            document_title,
            namespace.value
        )

        # Save PDF temporarily
        with tempfile.NamedTemporaryFile(
            delete=False,
            suffix=".pdf"
        ) as temp_file:

            temp_file.write(file_content)
            temp_path = temp_file.name

        # Extract PDF content
        documents = load_pdf(temp_path)

        if not documents:
            raise HTTPException(
                status_code=400,
                detail="No readable content found in the PDF."
            )

        # Split documents into chunks
        chunks = split_documents(documents)

        if not chunks:
            raise HTTPException(
                status_code=400,
                detail="Unable to create document chunks."
            )

        logger.info(
            "PDF processed. Pages: %d | Chunks: %d",
            len(documents),
            len(chunks)
        )

        # Store chunks in Pinecone
        response = store_documents(
            chunks=chunks,
            title=document_title,
            category=namespace.value,
            namespace=namespace.value
        )

        logger.info(
            "PDF uploaded successfully: %s",
            document_title
        )

        return {
            "message": "PDF uploaded successfully!",
            "filename": file.filename,
            "title": document_title,
            "namespace": namespace.value,
            "total_pages": len(documents),
            "total_chunks": len(chunks),
            "uploaded_count": response.upserted_count
        }

    except HTTPException:
        raise

    except Exception:

        logger.exception(
            "Error occurred while processing PDF upload."
        )

        raise HTTPException(
            status_code=500,
            detail="Unable to process and upload PDF. Check server logs for details."
        )

    finally:

        # Remove temporary PDF
        if temp_path and os.path.exists(temp_path):
            os.remove(temp_path)

        # Close uploaded file
        file.file.close()
